namespace Tetriblox.Puzzle.Bosses
{
    /// <summary>
    /// Tracks a boss's hit points for the duration of a level.
    /// </summary>
    public class BossHealth
    {
        public int MaxHp { get; private set; }
        public int CurrentHp { get; private set; }
        public bool IsDefeated => CurrentHp <= 0;

        public void Initialize(int maxHp)
        {
            MaxHp = maxHp;
            CurrentHp = maxHp;
        }

        /// <summary>Sets HP directly from an authoritative Integrity value (see BossCoreBlock).</summary>
        public void SetCurrentHp(int newHp)
        {
            CurrentHp = newHp < 0 ? 0 : newHp;
        }
    }
}
