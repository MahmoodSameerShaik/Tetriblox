using System;
using System.Collections.Generic;
using Tetriblox.Gameplay.Random;

namespace Tetriblox.Gameplay.Pieces
{
    /// <summary>
    /// Implements standard Tetris 7-bag randomizer piece generator.
    /// Guarantees that every 7-piece batch contains exactly one of each tetromino type.
    /// </summary>
    public class BagRandomPieceProvider : IPieceProvider
    {
        private readonly IRandomProvider _random;
        private readonly List<TetrominoType> _queue = new();
        private readonly List<TetrominoType> _bag = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="BagRandomPieceProvider"/> class.
        /// </summary>
        /// <param name="random">Random number provider.</param>
        public BagRandomPieceProvider(IRandomProvider random)
        {
            _random = random;
            Reset();
        }

        /// <inheritdoc />
        public TetrominoType NextPiece()
        {
            if (_queue.Count < 7)
            {
                RefillQueue();
            }

            TetrominoType next = _queue[0];
            _queue.RemoveAt(0);
            return next;
        }

        /// <inheritdoc />
        public IReadOnlyList<TetrominoType> PeekQueue(int count)
        {
            while (_queue.Count < count)
            {
                RefillQueue();
            }

            List<TetrominoType> peekList = new(count);
            for (int i = 0; i < count; i++)
            {
                peekList.Add(_queue[i]);
            }
            return peekList;
        }

        /// <inheritdoc />
        public void Reset()
        {
            _queue.Clear();
            RefillQueue();
        }

        private void RefillQueue()
        {
            _bag.Clear();
            _bag.Add(TetrominoType.I);
            _bag.Add(TetrominoType.O);
            _bag.Add(TetrominoType.T);
            _bag.Add(TetrominoType.S);
            _bag.Add(TetrominoType.Z);
            _bag.Add(TetrominoType.J);
            _bag.Add(TetrominoType.L);

            // Fisher-Yates shuffle using IRandomProvider
            for (int i = _bag.Count - 1; i > 0; i--)
            {
                int swapIndex = _random.Next(0, i + 1);
                TetrominoType temp = _bag[i];
                _bag[i] = _bag[swapIndex];
                _bag[swapIndex] = temp;
            }

            _queue.AddRange(_bag);
        }
    }
}
