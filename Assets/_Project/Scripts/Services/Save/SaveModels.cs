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

        /// <summary>
        /// Active daily/weekly challenge selection and progress.
        /// </summary>
        public PlayerChallengeState Challenges = new();

        /// <summary>
        /// Player identity (Sprint 13) - populated by IAuthenticationService, synced by ICloudSaveService.
        /// </summary>
        public PlayerAccount Account = new();

        /// <summary>
        /// Local personal-best scores per leaderboard id (Sprint 13) - see ILeaderboardService.
        /// </summary>
        public List<LeaderboardPersonalBest> LeaderboardBests = new();

        /// <summary>
        /// Transaction ids already applied, so a replayed/duplicate purchase callback can't grant
        /// the same reward twice (Sprint 13 Part 11 security).
        /// </summary>
        public List<string> ProcessedPurchaseIds = new();
    }

    /// <summary>
    /// Player identity/account state - Sprint 13 Part 2.
    /// </summary>
    [Serializable]
    public class PlayerAccount
    {
        public string PlayerId = string.Empty;
        public string DisplayName = string.Empty;
        public string AvatarId = string.Empty;
        public string DeviceId = string.Empty;
        public string LastSyncTime = string.Empty;
        public bool IsAnonymous = true;
    }

    /// <summary>
    /// A player's best recorded score for one leaderboard id - Sprint 13 Part 4.
    /// </summary>
    [Serializable]
    public class LeaderboardPersonalBest
    {
        public string LeaderboardId = string.Empty;
        public int BestScore = 0;
        public string AchievedAtIso = string.Empty;
    }

    /// <summary>
    /// Tracks the currently active daily and weekly challenge, their progress, and claim state.
    /// </summary>
    [Serializable]
    public class PlayerChallengeState
    {
        public string CurrentDailyChallengeId = string.Empty;
        public int DailyProgress = 0;
        public bool DailyCompleted = false;
        public bool DailyRewardClaimed = false;
        public string LastDailyChallengeDate = string.Empty;

        public string CurrentWeeklyChallengeId = string.Empty;
        public int WeeklyProgress = 0;
        public bool WeeklyCompleted = false;
        public bool WeeklyRewardClaimed = false;
        public string LastWeeklyChallengeDate = string.Empty;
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

        /// <summary>Sprint 15: true once the first-time gameplay tutorial has been shown/dismissed.</summary>
        public bool HasSeenTutorial = false;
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

        // Sprint 12 Accessibility
        /// <summary>"None"/"Protanopia"/"Deuteranopia"/"Tritanopia".</summary>
        public string ColorBlindMode = "None";
        public bool ReducedMotion = false;
        public bool ReducedParticles = false;
        public bool LargeTextMode = false;
        public bool HighContrastMode = false;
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

        // Sprint 11 Statistics
        public int BossWins = 0;
        public int PerfectClears = 0;

        /// <summary>Fastest level completion time in seconds. -1 means no completion recorded yet.</summary>
        public float FastestLevelCompletionSeconds = -1f;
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
