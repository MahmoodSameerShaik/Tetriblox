using System;
using System.Collections.Generic;

namespace Tetriblox.Services.Save
{
    /// <summary>
    /// Represents overall player save file wrapper, featuring schema versioning.
    /// </summary>
    [Serializable]
    public class PlayerSaveData
    {
        /// <summary>
        /// Schema version to support data migrations.
        /// </summary>
        public int Version = 1;

        /// <summary>
        /// Unlocked levels, completed star ratings, and progress map nodes.
        /// </summary>
        public PlayerProgress Progress = new();

        /// <summary>
        /// Currencies, purchase logs, and unlocked skins.
        /// </summary>
        public PlayerInventory Inventory = new();

        /// <summary>
        /// User sound levels, language toggles, and gameplay options.
        /// </summary>
        public PlayerSettings Settings = new();

        /// <summary>
        /// Aggregate metrics like total blocks dropped and levels played.
        /// </summary>
        public GameStatistics Statistics = new();
    }

    /// <summary>
    /// Tracks world levels completion status.
    /// </summary>
    [Serializable]
    public class PlayerProgress
    {
        public int CurrentWorld = 1;
        public int MaxUnlockedLevel = 1;
        public List<LevelCompletionRecord> CompletedLevels = new();
    }

    [Serializable]
    public class LevelCompletionRecord
    {
        public string LevelId = string.Empty;
        public int StarsEarned = 0;
        public int HighScore = 0;
        public bool Completed = false;
    }

    /// <summary>
    /// Tracks in-game player items and economy state.
    /// </summary>
    [Serializable]
    public class PlayerInventory
    {
        public int Coins = 100;
        public int Gems = 10;
        public int Keys = 5;
        public List<string> UnlockedThemes = new() { "Default" };
        public string ActiveTheme = "Default";
    }

    /// <summary>
    /// Tracks sound and visual player settings.
    /// </summary>
    [Serializable]
    public class PlayerSettings
    {
        public float SoundVolume = 0.8f;
        public float MusicVolume = 0.6f;
        public bool HapticsEnabled = true;
        public bool NotificationsEnabled = true;
        public string Language = "en";
    }

    /// <summary>
    /// Tracks total game metrics for analytics and achievements.
    /// </summary>
    [Serializable]
    public class GameStatistics
    {
        public int TotalLevelsPlayed = 0;
        public int TotalLevelsWon = 0;
        public int TotalRetries = 0;
        public int TotalLinesCleared = 0;
        public int TotalPowerupsUsed = 0;
    }
}
