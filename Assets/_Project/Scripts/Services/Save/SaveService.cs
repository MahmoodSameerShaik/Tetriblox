using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Services.Save
{
    /// <summary>
    /// Implements player save/load operations using local JSON serialization.
    /// </summary>
    public class SaveService : ISaveService
    {
        private const string ChecksumFileSuffix = ".checksum";
        private const string BackupFileSuffix = ".bak";

        private readonly ITetribloxLogger _logger;
        private readonly SaveMigrator _migrator;
        private readonly string _saveFilePath;
        private int _batchDepth;
        private bool _pendingSaveInBatch;

        /// <inheritdoc />
        public PlayerSaveData CurrentSaveData { get; private set; }

        /// <inheritdoc />
        public int DiskWriteCount { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="SaveService"/> class.
        /// </summary>
        /// <param name="logger">Logger dependency.</param>
        public SaveService(ITetribloxLogger logger)
        {
            _logger = logger;
            _migrator = new SaveMigrator(logger);
            _saveFilePath = Path.Combine(Application.persistentDataPath, "player_progress.json");
            CurrentSaveData = new PlayerSaveData();
            EnsureBoosterDefaults();
        }

        /// <inheritdoc />
        public void Save()
        {
            // Ensure target schema matches latest migration target version
            CurrentSaveData.Version = SaveMigrator.TargetVersion;

            if (_batchDepth > 0)
            {
                // Defer the actual disk write until the outermost EndBatch() - CurrentSaveData is a
                // single shared in-memory object, so only the final write in a batch matters; every
                // call site outside a batch scope is completely unaffected and writes immediately.
                _pendingSaveInBatch = true;
                return;
            }

            WriteToDisk();
        }

        /// <inheritdoc />
        public void BeginBatch()
        {
            _batchDepth++;
        }

        /// <inheritdoc />
        public void EndBatch()
        {
            if (_batchDepth <= 0)
            {
                _logger.Log(LogSeverity.Warning, "EndBatch() called without a matching BeginBatch() - ignoring.", "SAVE_SYSTEM");
                return;
            }

            _batchDepth--;
            if (_batchDepth == 0 && _pendingSaveInBatch)
            {
                _pendingSaveInBatch = false;
                WriteToDisk();
            }
        }

        private void WriteToDisk()
        {
            try
            {
                BackupCurrentSaveIfValid();

                string json = JsonUtility.ToJson(CurrentSaveData, prettyPrint: true);
                File.WriteAllText(_saveFilePath, json);
                File.WriteAllText(_saveFilePath + ChecksumFileSuffix, ComputeChecksum(json));
                DiskWriteCount++;
                _logger.Log(LogSeverity.Info, $"Save file successfully written to {_saveFilePath}", "SAVE_SYSTEM");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to write player save data file", "SAVE_SYSTEM");
            }
        }

        /// <summary>Sprint 15: copies the CURRENT on-disk save (before it's overwritten by this
        /// write) to a .bak sidecar - but only if it's actually valid (checksum matches). Never
        /// backs up an already-corrupt file, which would defeat the point of having a backup to
        /// recover from later.</summary>
        private void BackupCurrentSaveIfValid()
        {
            if (!File.Exists(_saveFilePath)) return;

            try
            {
                string checksumPath = _saveFilePath + ChecksumFileSuffix;
                if (!File.Exists(checksumPath)) return; // no checksum recorded yet - nothing verified to back up

                string currentJson = File.ReadAllText(_saveFilePath);
                string expectedChecksum = File.ReadAllText(checksumPath).Trim();
                if (!string.Equals(expectedChecksum, ComputeChecksum(currentJson), StringComparison.OrdinalIgnoreCase))
                {
                    return; // current file is already corrupt - don't propagate corruption into the backup
                }

                File.WriteAllText(_saveFilePath + BackupFileSuffix, currentJson);
                File.WriteAllText(_saveFilePath + BackupFileSuffix + ChecksumFileSuffix, expectedChecksum);
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to update save backup (non-fatal - continuing with the primary save write)", "SAVE_SYSTEM");
            }
        }

        /// <summary>Sprint 15: attempts recovery from the .bak backup (only if it exists AND its
        /// own checksum is valid). Returns null if no usable backup exists, in which case the
        /// caller falls back to a fresh default save exactly as before this sprint.</summary>
        private PlayerSaveData? TryRecoverFromBackup()
        {
            string backupPath = _saveFilePath + BackupFileSuffix;
            string backupChecksumPath = backupPath + ChecksumFileSuffix;

            if (!File.Exists(backupPath) || !File.Exists(backupChecksumPath)) return null;

            try
            {
                string backupJson = File.ReadAllText(backupPath);
                string expectedChecksum = File.ReadAllText(backupChecksumPath).Trim();
                if (!string.Equals(expectedChecksum, ComputeChecksum(backupJson), StringComparison.OrdinalIgnoreCase))
                {
                    return null; // backup itself is corrupt too
                }

                return JsonUtility.FromJson<PlayerSaveData>(backupJson);
            }
            catch
            {
                return null;
            }
        }

        /// <inheritdoc />
        public void Load()
        {
            try
            {
                if (!File.Exists(_saveFilePath))
                {
                    _logger.Log(LogSeverity.Info, "No save file found. Initializing new player progress.", "SAVE_SYSTEM");
                    CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
                    CurrentSaveData.Progress.LastKeyRegenTime = DateTime.UtcNow.ToString("o");
                    EnsureBoosterDefaults();
                    Save();
                    return;
                }

                string json = File.ReadAllText(_saveFilePath);

                // Verify integrity only if a checksum sidecar exists - pre-Sprint-13 saves have
                // none, and treating that as "no checksum recorded yet" (rather than "tampered")
                // keeps every existing save loading normally instead of being wrongly reset.
                string checksumPath = _saveFilePath + ChecksumFileSuffix;
                if (File.Exists(checksumPath))
                {
                    string expectedChecksum = File.ReadAllText(checksumPath).Trim();
                    string actualChecksum = ComputeChecksum(json);
                    if (!string.Equals(expectedChecksum, actualChecksum, StringComparison.OrdinalIgnoreCase))
                    {
                        if (TryRecoverAndAdopt("Save file checksum mismatch")) return;
                        _logger.Log(LogSeverity.Warning, "Save file checksum mismatch and no valid backup available - resetting progress.", "SAVE_SYSTEM");
                        CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
                        EnsureBoosterDefaults();
                        return;
                    }
                }

                PlayerSaveData loaded = JsonUtility.FromJson<PlayerSaveData>(json);

                if (loaded == null)
                {
                    if (TryRecoverAndAdopt("Failed to deserialize save file")) return;
                    _logger.Log(LogSeverity.Warning, "Failed to deserialize save file and no valid backup available - resetting progress.", "SAVE_SYSTEM");
                    CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
                    EnsureBoosterDefaults();
                    return;
                }

                // Execute migrations if version mismatch
                bool migrated = _migrator.Migrate(loaded);
                CurrentSaveData = loaded;
                EnsureBoosterDefaults();

                bool keysRegenerated = UpdateKeyRegeneration();

                if (migrated || keysRegenerated)
                {
                    Save(); // Persist migrated or updated structures immediately
                }
                
                _logger.Log(LogSeverity.Info, "Player save data successfully loaded.", "SAVE_SYSTEM");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Exception encountered loading save data - attempting backup recovery.", "SAVE_SYSTEM");
                if (TryRecoverAndAdopt("Load exception")) return;
                _logger.Log(LogSeverity.Warning, "No valid backup available after a load exception - resetting progress.", "SAVE_SYSTEM");
                CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
                EnsureBoosterDefaults();
            }
        }

        /// <summary>Sprint 15: tries to recover CurrentSaveData from the .bak backup and, if
        /// successful, heals the primary save file with the recovered data. Returns false (no
        /// state changed) if no valid backup exists, so the caller can fall back to a fresh
        /// default save exactly as before this sprint.</summary>
        private bool TryRecoverAndAdopt(string reason)
        {
            PlayerSaveData? recovered = TryRecoverFromBackup();
            if (recovered == null) return false;

            _logger.Log(LogSeverity.Warning, $"{reason} - recovered from the last known-good backup instead of resetting progress.", "SAVE_SYSTEM");
            _migrator.Migrate(recovered);
            CurrentSaveData = recovered;
            EnsureBoosterDefaults();
            WriteToDisk(); // heal the primary save file with the recovered data
            return true;
        }

        /// <inheritdoc />
        public bool UpdateKeyRegeneration()
        {
            if (CurrentSaveData.Inventory.Keys >= 10)
            {
                // Capped already, clear time to prevent accumulation
                if (!string.IsNullOrEmpty(CurrentSaveData.Progress.LastKeyRegenTime))
                {
                    CurrentSaveData.Progress.LastKeyRegenTime = string.Empty;
                    return true;
                }
                return false;
            }

            if (string.IsNullOrEmpty(CurrentSaveData.Progress.LastKeyRegenTime))
            {
                CurrentSaveData.Progress.LastKeyRegenTime = DateTime.UtcNow.ToString("o");
                return true;
            }

            if (DateTime.TryParse(CurrentSaveData.Progress.LastKeyRegenTime, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastRegen))
            {
                TimeSpan elapsed = DateTime.UtcNow - lastRegen;
                double minutesElapsed = elapsed.TotalMinutes;

                if (minutesElapsed >= 15.0)
                {
                    int keysToAdd = (int)(minutesElapsed / 15.0);
                    int currentKeys = CurrentSaveData.Inventory.Keys;
                    int newKeys = Math.Min(10, currentKeys + keysToAdd);

                    CurrentSaveData.Inventory.Keys = newKeys;

                    if (newKeys >= 10)
                    {
                        CurrentSaveData.Progress.LastKeyRegenTime = string.Empty;
                    }
                    else
                    {
                        DateTime nextRegen = lastRegen.AddMinutes(keysToAdd * 15.0);
                        CurrentSaveData.Progress.LastKeyRegenTime = nextRegen.ToString("o");
                    }

                    _logger.Log(LogSeverity.Info, $"Regenerated {keysToAdd} keys (Total: {newKeys})", "SAVE_SYSTEM");
                    return true;
                }
            }
            else
            {
                CurrentSaveData.Progress.LastKeyRegenTime = DateTime.UtcNow.ToString("o");
                return true;
            }

            return false;
        }

        /// <inheritdoc />
        public void DeleteSave()
        {
            try
            {
                if (File.Exists(_saveFilePath))
                {
                    File.Delete(_saveFilePath);
                }
                string checksumPath = _saveFilePath + ChecksumFileSuffix;
                if (File.Exists(checksumPath))
                {
                    File.Delete(checksumPath);
                }
                string backupPath = _saveFilePath + BackupFileSuffix;
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                }
                string backupChecksumPath = backupPath + ChecksumFileSuffix;
                if (File.Exists(backupChecksumPath))
                {
                    File.Delete(backupChecksumPath);
                }
                CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
                EnsureBoosterDefaults();
                _logger.Log(LogSeverity.Info, "Save file deleted. Progress reset.", "SAVE_SYSTEM");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to delete player save data file", "SAVE_SYSTEM");
            }
        }

        private static string ComputeChecksum(string json)
        {
            using SHA256 sha256 = SHA256.Create();
            byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(json));
            return BitConverter.ToString(hashBytes).Replace("-", "");
        }

        private void EnsureBoosterDefaults()
        {
            if (CurrentSaveData == null) return;
            if (CurrentSaveData.Inventory == null) CurrentSaveData.Inventory = new PlayerInventory();
            if (CurrentSaveData.Inventory.Boosters == null) CurrentSaveData.Inventory.Boosters = new List<BoosterSaveState>();

            var defaultBoosterIds = new[] { "Undo", "Hammer", "Bomb", "Shuffle", "Freeze", "Hint" };
            foreach (var bId in defaultBoosterIds)
            {
                if (!CurrentSaveData.Inventory.Boosters.Exists(b => b.BoosterId == bId))
                {
                    CurrentSaveData.Inventory.Boosters.Add(new BoosterSaveState
                    {
                        BoosterId = bId,
                        Count = 3,
                        Unlocked = true,
                        Owned = 3,
                        Purchased = 0,
                        Used = 0,
                        FreeGiven = 3,
                        RewardSource = "DefaultInit"
                    });
                }
            }
        }
    }
}
