using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Puzzle.Obstacles;

namespace Tetriblox.Puzzle.Bosses
{
    /// <summary>
    /// The boss's damageable core, placed on the board by BossManager. Behaves exactly like
    /// StoneBlock (takes damage from line clears adjacent to it, not direct clears) - defeating
    /// a boss uses the same damage model every other multi-hit obstacle already uses, rather
    /// than inventing a new player-facing mechanic. ObstacleManager already publishes
    /// ObstacleDamagedEvent on every Integrity change, which is how BossManager tracks HP.
    /// </summary>
    public class BossCoreBlock : BoardEntity
    {
        public override string TypeName => "BossCoreBlock";

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Direct clears do not destroy the boss core; must hit adjacent lines like StoneBlock.
        }

        public override void OnLineClearedAdjacent(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            cell.Integrity--;
            if (cell.Integrity <= 0)
            {
                cell = CellState.Empty;
            }
        }
    }
}
