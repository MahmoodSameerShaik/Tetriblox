using System;
using System.Collections.Generic;

namespace Tetriblox.Puzzle.Challenges
{
    /// <summary>
    /// A single rotating challenge template. Mirrors Missions.MissionDefinition's shape - loaded
    /// from a JSON catalog the same way, but selected deterministically by date instead of
    /// randomly, and only one is active at a time (not a batch of 3).
    /// </summary>
    [Serializable]
    public class ChallengeDefinition
    {
        public string Id = string.Empty;
        public string Description = string.Empty;

        /// <summary>
        /// ClearLines, CompleteLevel, WinWithoutBoosters, ReachScore, DestroyObstacle,
        /// CompleteUnderTime (daily); CompleteLevels, EarnStars, DestroyObstacles, UseBoosters,
        /// CollectItems (weekly).
        /// </summary>
        public string ChallengeType = string.Empty;

        public int TargetValue = 1;

        /// <summary>Optional: obstacle type, level id, or collectible id, depending on ChallengeType.</summary>
        public string TargetItem = string.Empty;

        /// <summary>Matches Tetriblox.Puzzle.Economy.RewardService.RewardType ("Coins"/"Gems"/"Booster"/"XP"/"Chest").</summary>
        public string RewardType = "Coins";
        public int RewardAmount = 50;

        /// <summary>
        /// For RewardType "Booster" (booster id) or "Chest" (chest tier, e.g. "Gold"/"Silver") -
        /// RewardService.GrantReward uses this id semantically for those two types. Ignored
        /// (falls back to this challenge's own Id, harmless) for Coins/Gems/XP.
        /// </summary>
        public string RewardItemId = string.Empty;
    }

    [Serializable]
    public class ChallengeCatalogSchema
    {
        public List<ChallengeDefinition> Challenges = new();
    }
}
