using System;
using System.Collections.Generic;

namespace Tetriblox.Puzzle.Levels
{
    /// <summary>
    /// Describes how difficulty should ramp across a world's level sequence.
    /// </summary>
    [Serializable]
    public class WorldDifficultyCurve
    {
        public float StartDifficulty = 1f;
        public float EndDifficulty = 8f;

        /// <summary>
        /// "Linear", "EaseIn", "EaseOut", or "Plateau" - interpretation is left to content tooling.
        /// </summary>
        public string CurveType = "Linear";
    }

    /// <summary>
    /// Reward payout for a contiguous range of level indices within a world (1-based, inclusive).
    /// </summary>
    [Serializable]
    public class WorldRewardTier
    {
        public int FromLevelIndex = 1;
        public int ToLevelIndex = 25;
        public int Coins = 100;
        public int Gems = 10;
        public int Xp = 50;
    }

    /// <summary>
    /// Represents a playable world containing a group of levels, theme configs, and completions.
    /// </summary>
    [Serializable]
    public class WorldDefinition
    {
        public int Version = 1;

        public string WorldId = string.Empty;
        public string WorldName = string.Empty;
        public string Description = string.Empty;
        public string ThemeId = "Default";
        public string UnlockRequirement = string.Empty; // Empty if unlocked by default
        public string BossLevelId = string.Empty;
        public List<string> LevelIds = new();

        // Legacy flat reward fields - kept for backward compatibility with RewardManager/
        // GameController, which still read these directly. RewardTable is the richer,
        // per-level-range successor; both may be populated simultaneously.
        public int RewardCoins = 100;
        public int RewardGems = 10;

        /// <summary>
        /// Music track id for this world's map/gameplay ambience. Mirrors ThemeDefinition.MusicId;
        /// duplicated here so a world can override its theme's default track if needed.
        /// </summary>
        public string MusicId = string.Empty;

        /// <summary>
        /// World-map background sprite path. Mirrors ThemeDefinition.BackgroundSpritePath;
        /// duplicated here for the same override reason as MusicId.
        /// </summary>
        public string BackgroundSpritePath = string.Empty;

        /// <summary>
        /// Obstacle type names (ObstacleRegistry keys) available for levels in this world.
        /// </summary>
        public List<string> ObstacleSet = new();

        /// <summary>
        /// Sprint 9 board-entity type names (ObstacleRegistry keys) available for levels in this world.
        /// </summary>
        public List<string> AvailableMechanics = new();

        /// <summary>
        /// Collectible ids available in this world. Schema-only until the Collectibles framework exists.
        /// </summary>
        public List<string> Collectibles = new();

        public WorldDifficultyCurve DifficultyCurve = new();

        /// <summary>
        /// Per-level-range reward payouts. If empty, RewardCoins/RewardGems apply uniformly instead.
        /// </summary>
        public List<WorldRewardTier> RewardTable = new();

        public List<string> LoadingTips = new();

        public string WorldIntroText = string.Empty;
        public string WorldOutroText = string.Empty;
    }
}
