using System;
using System.Collections.Generic;

namespace Tetriblox.Puzzle.Levels
{
    /// <summary>
    /// Represents a playable world containing a group of levels, theme configs, and completions.
    /// </summary>
    [Serializable]
    public class WorldDefinition
    {
        public string WorldId = string.Empty;
        public string WorldName = string.Empty;
        public string Description = string.Empty;
        public string ThemeId = "Default";
        public string UnlockRequirement = string.Empty; // Empty if unlocked by default
        public string BossLevelId = string.Empty;
        public List<string> LevelIds = new();
        public int RewardCoins = 100;
        public int RewardGems = 10;
    }
}
