namespace Tetriblox.Puzzle.Bosses
{
    /// <summary>
    /// Base for the interval-gated "spawn one obstacle every N turns" pattern shared by all
    /// four bosses - each only differs in BossType and which existing obstacle it spawns.
    /// </summary>
    public abstract class IntervalSpawnBossBehaviour : IBossBehaviour
    {
        public abstract string BossType { get; }
        protected abstract string SpawnEntityType { get; }

        public string? Evaluate(int currentHp, int maxHp, int turnCount, int actionInterval)
        {
            if (actionInterval <= 0) return null;
            if (turnCount <= 0 || turnCount % actionInterval != 0) return null;
            return SpawnEntityType;
        }
    }

    /// <summary>Periodically tangles the board with WoodBlock - fits the forest theme, and WoodBlock
    /// breaks in a single adjacent line clear so it never permanently locks the player out.</summary>
    public class ForestGuardianBoss : IntervalSpawnBossBehaviour
    {
        public override string BossType => "ForestGuardian";
        protected override string SpawnEntityType => "WoodBlock";
    }

    /// <summary>Periodically spawns IceBlock, slowing the player down with multi-hit obstacles.</summary>
    public class IceTitanBoss : IntervalSpawnBossBehaviour
    {
        public override string BossType => "IceTitan";
        protected override string SpawnEntityType => "IceBlock";
    }

    /// <summary>Periodically spawns TntBlock, reusing the Sprint 9 explosive entity for a
    /// volcano-themed hazard rather than inventing a new one.</summary>
    public class VolcanoBoss : IntervalSpawnBossBehaviour
    {
        public override string BossType => "Volcano";
        protected override string SpawnEntityType => "TntBlock";
    }

    /// <summary>Periodically spawns SteelBlock - indestructible, mechanical, fits the theme.</summary>
    public class MachineBoss : IntervalSpawnBossBehaviour
    {
        public override string BossType => "Machine";
        protected override string SpawnEntityType => "SteelBlock";
    }

    /// <summary>Small registry resolving a BossConfig.BossType string to its behaviour.</summary>
    public static class BossBehaviourRegistry
    {
        public static IBossBehaviour? Get(string bossType)
        {
            return bossType switch
            {
                "ForestGuardian" => new ForestGuardianBoss(),
                "IceTitan" => new IceTitanBoss(),
                "Volcano" => new VolcanoBoss(),
                "Machine" => new MachineBoss(),
                _ => null
            };
        }
    }
}
