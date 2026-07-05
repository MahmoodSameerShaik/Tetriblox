using System;
using System.IO;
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
                    Save();
                    return;
                }

                string json = File.ReadAllText(_saveFilePath);
                PlayerSaveData loaded = JsonUtility.FromJson<PlayerSaveData>(json);

                if (loaded == null)
                {
                    _logger.Log(LogSeverity.Warning, "Failed to deserialize save file. Resetting progress.", "SAVE_SYSTEM");
                    CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
                    return;
                }

                // Execute migrations if version mismatch
                bool migrated = _migrator.Migrate(loaded);
                CurrentSaveData = loaded;

                if (migrated)
                {
                    Save(); // Persist migrated structure immediately
                }
                
                _logger.Log(LogSeverity.Info, "Player save data successfully loaded.", "SAVE_SYSTEM");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Exception encountered loading save data. Initializing default save fallback.", "SAVE_SYSTEM");
                CurrentSaveData = new PlayerSaveData { Version = SaveMigrator.TargetVersion };
            }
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
                _logger.Log(LogSeverity.Info, "Save file deleted. Progress reset.", "SAVE_SYSTEM");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to delete player save data file", "SAVE_SYSTEM");
            }
        }
    }
}
