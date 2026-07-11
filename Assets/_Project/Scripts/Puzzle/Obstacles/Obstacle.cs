using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;

namespace Tetriblox.Puzzle.Obstacles
{
    /// <summary>
    /// Contract for any object placed on the board grid (obstacles, and future
    /// collectibles/traps/spawners). See <see cref="BoardEntity"/> for the base
    /// implementation every concrete entity should derive from.
    /// </summary>
    public interface IBoardEntity
    {
        string TypeName { get; }
        void Initialize(Gameplay.Board.Board board, Vector2I position);
        void OnPieceLocked(Gameplay.Board.Board board, Vector2I position, ref CellState cell, Vector2I[] blocks);
        void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell);
        void OnLineClearedAdjacent(Gameplay.Board.Board board, Vector2I position, ref CellState cell);
        void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell);
        bool IsBlocking();
    }

    /// <summary>
    /// Base class representing custom grid block cell behaviors.
    /// Interacts with line clears, turn completions, piece placements, and triggers.
    /// </summary>
    public abstract class BoardEntity : IBoardEntity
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
        /// Turn-count-aware overload for entities whose behavior depends on elapsed turns
        /// (conveyors, timed lasers). Defaults to the turn-count-agnostic overload above,
        /// so existing entities are unaffected. Overriding this instead of the 3-parameter
        /// version gives access to a replay-safe turn counter without reaching for
        /// non-deterministic timing (e.g. Time.frameCount).
        /// </summary>
        public virtual void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell, int turnCount)
            => OnTurnFinished(board, position, ref cell);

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
