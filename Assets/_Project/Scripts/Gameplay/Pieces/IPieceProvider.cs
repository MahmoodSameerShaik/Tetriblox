using System.Collections.Generic;

namespace Tetriblox.Gameplay.Pieces
{
    /// <summary>
    /// Service responsible for supplying tetromino pieces to the gameplay engine.
    /// Exposes a look-ahead queue for user HUD previews.
    /// </summary>
    public interface IPieceProvider
    {
        /// <summary>
        /// Pop the next tetromino type from the active queue.
        /// </summary>
        TetrominoType NextPiece();

        /// <summary>
        /// Peeks at the upcoming pieces in the queue without removing them.
        /// </summary>
        /// <param name="count">How many upcoming pieces to preview.</param>
        IReadOnlyList<TetrominoType> PeekQueue(int count);

        /// <summary>
        /// Resets the generator queue.
        /// </summary>
        void Reset();
    }
}
