using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Services.Save
{
    /// <summary>
    /// Implements player save/load operations using local JSON serialization.
    /// </summary>
    public class SaveService : ISaveService
    {
        private readonly ITetribloxLogger _logger;
        private readonly SaveMigrator _migrator;
        private readonly string _saveFilePath;

        /// <inheritdoc />
        public PlayerSaveData CurrentSaveData { get; private set; }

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
            try
            {
                // Ensure target schema matches latest migration target version
                CurrentSaveData.Version = SaveMigrator.TargetVersion;
                string json = JsonUtility.ToJson(CurrentSaveData, prettyPrint: true);
                File.WriteAllText(_saveFilePath, json);
                _logger.Log(LogSeverity.Info, $"Save file successfully written to {_saveFilePath}", "SAVE_SYSTEM");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to write player save data file", "SAVE_SYSTEM");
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
                PlayerSaveData loaded = JsonUtility.FromJson<PlayerSaveData>(json);

                if (loaded == null)
                {
                    _logger.Log(LogSeverity.Warning, "Failed to deserialize save file. Resetting progress.", "SAVE_SYSTEM");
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
                _logger.LogException(ex, "Exception encountered loading save data. Initializing default save fallback.", "SAVE_SYSTEM");
                CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
                EnsureBoosterDefaults();
            }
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
                CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
                EnsureBoosterDefaults();
                _logger.Log(LogSeverity.Info, "Save file deleted. Progress reset.", "SAVE_SYSTEM");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to delete player save data file", "SAVE_SYSTEM");
            }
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
