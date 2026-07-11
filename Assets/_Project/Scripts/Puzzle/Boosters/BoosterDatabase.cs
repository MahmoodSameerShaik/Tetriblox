using System;
using System.Collections.Generic;

namespace Tetriblox.Puzzle.Boosters
{
    [Serializable]
    public class BoosterDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public string IconName = string.Empty;
        public int CoinCost = 100;
        public int GemCost = 5;
        public int UnlockStage = 1;
        public float Cooldown = 0f;
        public string EffectType = string.Empty;
    }

    public static class BoosterDatabase
    {
        private static readonly Dictionary<string, BoosterDefinition> Registry = new()
        {
            ["Undo"] = new BoosterDefinition
            {
                Id = "Undo",
                Name = "Undo",
                Description = "Rewinds the board and states to the previous move.",
                IconName = "icon_undo",
                CoinCost = 150,
                GemCost = 5,
                UnlockStage = 1,
                Cooldown = 0f,
                EffectType = "Undo"
            },
            ["Hammer"] = new BoosterDefinition
            {
                Id = "Hammer",
                Name = "Hammer",
                Description = "Smashes and clears any single block on the grid.",
                IconName = "icon_hammer",
                CoinCost = 200,
                GemCost = 8,
                UnlockStage = 1,
                Cooldown = 0f,
                EffectType = "SingleClear"
            },
            ["Bomb"] = new BoosterDefinition
            {
                Id = "Bomb",
                Name = "Bomb",
                Description = "Detonates a 3x3 block area centered around a tile.",
                IconName = "icon_bomb",
                CoinCost = 350,
                GemCost = 15,
                UnlockStage = 2,
                Cooldown = 0f,
                EffectType = "AreaClear"
            },
            ["Shuffle"] = new BoosterDefinition
            {
                Id = "Shuffle",
                Name = "Shuffle",
                Description = "Shuffles and randomizes the upcoming piece queue.",
                IconName = "icon_shuffle",
                CoinCost = 100,
                GemCost = 3,
                UnlockStage = 1,
                Cooldown = 0f,
                EffectType = "ShuffleQueue"
            },
            ["Freeze"] = new BoosterDefinition
            {
                Id = "Freeze",
                Name = "Freeze Time",
                Description = "Freezes game time, gravity, and lock delays for 15 seconds.",
                IconName = "icon_freeze",
                CoinCost = 250,
                GemCost = 10,
                UnlockStage = 3,
                Cooldown = 0f,
                EffectType = "FreezeTime"
            },
            ["Hint"] = new BoosterDefinition
            {
                Id = "Hint",
                Name = "Hint",
                Description = "Renders premium visual guides for the best placement.",
                IconName = "icon_hint",
                CoinCost = 120,
                GemCost = 4,
                UnlockStage = 1,
                Cooldown = 0f,
                EffectType = "ShowHint"
            }
        };

        public static BoosterDefinition? Get(string id)
        {
            if (Registry.TryGetValue(id, out var def)) return def;
            return null;
        }

        public static IEnumerable<BoosterDefinition> GetAll()
        {
            return Registry.Values;
        }
    }
}
