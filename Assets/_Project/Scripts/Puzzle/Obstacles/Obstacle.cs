using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;

namespace Tetriblox.Puzzle.Obstacles
{
    /// <summary>
    /// Base class representing custom grid block cell behaviors.
    /// Interacts with line clears, turn completions, piece placements, and triggers.
    /// </summary>
    public abstract class BoardEntity
    {
        /// <summary>
        /// Gets the distinct matching name representing this entity in JSON.
        /// </summary>
        public abstract string TypeName { get; }

        /// <summary>
        /// Triggered when the entity is initialized on the board.
        /// </summary>
        public virtual void Initialize(Gameplay.Board.Board board, Vector2I position) {}

        /// <summary>
        /// Triggered when a piece is locked onto the grid.
        /// </summary>
        public virtual void OnPieceLocked(Gameplay.Board.Board board, Vector2I position, ref CellState cell, Vector2I[] blocks) {}

        /// <summary>
        /// Triggered when the grid cell containing the entity is part of a line clear.
        /// </summary>
        public virtual void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            cell = CellState.Empty;
        }

        /// <summary>
        /// Triggered when a line clear happens adjacent to the entity (above, below, left, right).
        /// </summary>
        public virtual void OnLineClearedAdjacent(Gameplay.Board.Board board, Vector2I position, ref CellState cell) {}

        /// <summary>
        /// Triggered after a piece falls and a turn has finished.
        /// </summary>
        public virtual void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell) {}

        /// <summary>
        /// Returns true if this entity blocks standard tetromino movement/placement.
        /// </summary>
        public virtual bool IsBlocking() => true;
    }

    /// <summary>
    /// Legacy alias for BoardEntity blocks to preserve backward compatibility.
    /// </summary>
    public abstract class Obstacle : BoardEntity {}
}
