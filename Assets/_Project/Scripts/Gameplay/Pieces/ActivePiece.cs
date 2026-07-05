using System;

namespace Tetriblox.Gameplay.Pieces
{
    /// <summary>
    /// Tracks the position, orientation, and characteristics of the currently falling tetromino.
    /// </summary>
    public class ActivePiece
    {
        public TetrominoType Type { get; private set; }
        public Vector2I Position { get; set; }
        public RotationState Rotation { get; private set; }

        /// <summary>
        /// Fires when the active piece moves or rotates.
        /// </summary>
        public event Action? OnPieceStateChanged;

        public ActivePiece(TetrominoType type, Vector2I spawnPosition)
        {
            Reset(type, spawnPosition);
        }

        /// <summary>
        /// Re-initializes state for a new tetromino.
        /// </summary>
        public void Reset(TetrominoType type, Vector2I spawnPosition)
        {
            Type = type;
            Position = spawnPosition;
            Rotation = RotationState.Spawn;
            OnPieceStateChanged?.Invoke();
        }

        /// <summary>
        /// Computes absolute board cells occupied by this piece in its current position and rotation.
        /// </summary>
        public Vector2I[] GetBoardBlocks()
        {
            Vector2I[] localBlocks = TetrominoData.GetBlocks(Type, Rotation);
            Vector2I[] absoluteBlocks = new Vector2I[localBlocks.Length];
            for (int i = 0; i < localBlocks.Length; i++)
            {
                absoluteBlocks[i] = localBlocks[i] + Position;
            }
            return absoluteBlocks;
        }

        /// <summary>
        /// Calculates absolute board cells if the piece were placed at a target position and rotation.
        /// </summary>
        public Vector2I[] GetBoardBlocksAt(Vector2I targetPosition, RotationState targetRotation)
        {
            Vector2I[] localBlocks = TetrominoData.GetBlocks(Type, targetRotation);
            Vector2I[] absoluteBlocks = new Vector2I[localBlocks.Length];
            for (int i = 0; i < localBlocks.Length; i++)
            {
                absoluteBlocks[i] = localBlocks[i] + targetPosition;
            }
            return absoluteBlocks;
        }

        /// <summary>
        /// Slides the piece's position by an offset.
        /// </summary>
        public void Move(Vector2I offset)
        {
            Position += offset;
            OnPieceStateChanged?.Invoke();
        }

        /// <summary>
        /// Updates the rotation index.
        /// </summary>
        public void SetRotation(RotationState nextRotation)
        {
            Rotation = nextRotation;
            OnPieceStateChanged?.Invoke();
        }

        /// <summary>
        /// Helper to calculate the next rotation state in a given direction.
        /// </summary>
        /// <param name="direction">1 for Clockwise, -1 for CounterClockwise.</param>
        public RotationState GetNextRotationState(int direction)
        {
            int index = (int)Rotation;
            index = (index + direction) % 4;
            if (index < 0) index += 4;
            return (RotationState)index;
        }
    }
}
