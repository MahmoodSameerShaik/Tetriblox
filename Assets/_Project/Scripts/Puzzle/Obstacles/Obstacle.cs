using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;

namespace Tetriblox.Puzzle.Obstacles
{
    /// <summary>
    /// Base class representing custom grid block cell behaviors.
    /// Interacts with line clears and adjacent block placements.
    /// </summary>
    public abstract class Obstacle
    {
        /// <summary>
        /// Gets the distinct matching name representing this obstacle in JSON.
        /// </summary>
        public abstract string TypeName { get; }

        /// <summary>
        /// Triggered when the grid cell containing the obstacle is part of a line clear.
        /// </summary>
        public virtual void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // By default, obstacles are destroyed/removed on line clear
            cell = CellState.Empty;
        }

        /// <summary>
        /// Triggered when a line clear happens adjacent to the obstacle (above, below, left, right).
        /// </summary>
        public virtual void OnLineClearedAdjacent(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
        }
    }
}
