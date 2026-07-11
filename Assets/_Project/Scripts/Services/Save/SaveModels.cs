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

        /// <summary>
        /// Unlocked and active progress metrics for achievements.
        /// </summary>
        public List<PlayerAchievementRecord> Achievements = new();
    }

    /// <summary>
    /// Tracks world levels completion status.
    /// </summary>
    [Serializable]
    public class PlayerProgress
    {
        public int CurrentWorld = 1;
        public int MaxUnlockedWorld = 1;
        public int MaxUnlockedLevel = 1;
        public List<LevelCompletionRecord> CompletedLevels = new();
        public List<WorldCompletionRecord> CompletedWorlds = new();
        public string LastKeyRegenTime = string.Empty;

        // Player Leveling & XP
        public int PlayerLevel = 1;
        public int PlayerXp = 0;
        public int XpNeededForNextLevel = 100;
    }

    [Serializable]
    public class PlayerMissionRecord
    {
        public string MissionId = string.Empty;
        public int CurrentProgress = 0;
        public bool Completed = false;
        public bool RewardClaimed = false;
    }

    [Serializable]
    public class LevelCompletionRecord
    {
        public string LevelId = string.Empty;
        public int StarsEarned = 0;
        public int HighScore = 0;
        public bool Completed = false;
        
        // Sprint 7 Difficulty Analytics
        public int AttemptsCount = 0;
        public int WinsCount = 0;
        public int FailuresCount = 0;
        public float TotalCompletionTime = 0f;
        public int TotalMovesUsed = 0;
        public int TotalBoostersUsed = 0;
    }

    [Serializable]
    public class WorldCompletionRecord
    {
        public string WorldId = string.Empty;
        public bool Completed = false;
        public int StarsTotal = 0;
        public bool BossDefeated = false;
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
        public List<BoosterSaveState> Boosters = new();

        // Meta Economy
        public int LifetimeCoins = 100;
        public int LifetimeGems = 10;
        public int CoinsSpent = 0;
        public int GemsSpent = 0;
        public int BoostersPurchased = 0;
        public int DailyLoginStreak = 0;
        public string LastDailyClaimDate = string.Empty;
        public string LastOfflineRewardClaimDate = string.Empty;
        public List<string> OwnedChests = new();
        public List<PlayerMissionRecord> ActiveMissions = new();
        public string LastMissionRefreshDate = string.Empty;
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
        public bool VibrationEnabled = true;
        public bool PowerSaverEnabled = false;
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
        public float TotalPlayTime = 0f;
        public int TotalBlocksPlaced = 0;
        public int TotalObstaclesDestroyed = 0;

        // Sprint 6 Statistics
        public int BlocksDestroyed = 0;
        public int BombsUsed = 0;
        public int HammerUsed = 0;
        public int HintsUsed = 0;
        public int UndoUsed = 0;
        public int HighestCombo = 0;
        public int PerfectLevels = 0;
        public int TotalStars = 0;
        public int TotalCoins = 0;
        public int PerfectWins = 0;
        public int GamesPlayed = 0;
        public int TotalLosses = 0;
    }

    /// <summary>
    /// Model representing player achievement unlock progress.
    /// </summary>
    [Serializable]
    public class PlayerAchievementRecord
    {
        public string AchievementId = string.Empty;
        public int Progress = 0;
        public bool Unlocked = false;
        public string UnlockedTime = string.Empty;
    }

    /// <summary>
    /// Persistent state database tracker for a single booster item.
    /// </summary>
    [Serializable]
    public class BoosterSaveState
    {
        public string BoosterId = string.Empty;
        public int Count = 3;
        public bool Unlocked = true;
        public int Owned = 3;
        public int Purchased = 0;
        public int Used = 0;
        public int FreeGiven = 3;
        public string RewardSource = "DefaultInit";
        public int CoinsSpent = 0;
        public int GemsSpent = 0;
    }
}
