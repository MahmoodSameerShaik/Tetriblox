namespace Tetriblox.Puzzle.Bosses
{
    /// <summary>
    /// Pure decision logic for a boss's periodic attack pattern - deliberately has no board or
    /// event bus access, so implementations are trivially unit-testable and BossManager stays the
    /// single place that actually mutates game state (matching how BoardEntity/IBoardModifier
    /// keep their own logic side-effect-light and let a manager mediate everything else).
    /// </summary>
    public interface IBossBehaviour
    {
        /// <summary>Matches one of LevelDefinition.BossConfig.BossType's documented values.</summary>
        string BossType { get; }

        /// <summary>
        /// Called once per turn. Returns an ObstacleRegistry type name to spawn this turn
        /// (gated internally by actionInterval), or null if no action should be taken.
        /// </summary>
        string? Evaluate(int currentHp, int maxHp, int turnCount, int actionInterval);
    }
}
