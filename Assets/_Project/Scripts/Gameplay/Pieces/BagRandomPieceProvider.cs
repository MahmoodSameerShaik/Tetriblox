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
        private readonly List<TetrominoType> _allowedTypes;

        /// <summary>
        /// Initializes a new instance of the <see cref="BagRandomPieceProvider"/> class.
        /// </summary>
        /// <param name="random">Random number provider.</param>
        /// <param name="allowedTypes">Optional allowed tetromino types.</param>
        public BagRandomPieceProvider(IRandomProvider random, IEnumerable<TetrominoType>? allowedTypes = null)
        {
            _random = random;
            if (allowedTypes != null)
            {
                _allowedTypes = new List<TetrominoType>(allowedTypes);
            }
            else
            {
                _allowedTypes = new List<TetrominoType>
                {
                    TetrominoType.I, TetrominoType.O, TetrominoType.T,
                    TetrominoType.S, TetrominoType.Z, TetrominoType.J, TetrominoType.L
                };
            }

            if (_allowedTypes.Count == 0)
            {
                _allowedTypes.AddRange(new[] {
                    TetrominoType.I, TetrominoType.O, TetrominoType.T,
                    TetrominoType.S, TetrominoType.Z, TetrominoType.J, TetrominoType.L
                });
            }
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

            if (_queue.Count > 0 && (_queue[0] == TetrominoType.S || _queue[0] == TetrominoType.Z))
            {
                for (int i = 1; i < _queue.Count; i++)
                {
                    if (_queue[i] != TetrominoType.S && _queue[i] != TetrominoType.Z)
                    {
                        TetrominoType temp = _queue[0];
                        _queue[0] = _queue[i];
                        _queue[i] = temp;
                        break;
                    }
                }
            }
        }

        private void RefillQueue()
        {
            _bag.Clear();
            _bag.AddRange(_allowedTypes);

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
        public IReadOnlyList<TetrominoType> QueueCopy => _queue;

        public void RestoreQueue(IEnumerable<TetrominoType> queueState)
        {
            _queue.Clear();
            _queue.AddRange(queueState);
        }

        public void ShuffleQueue()
        {
            _queue.Clear();
            RefillQueue();
        }
    }
}
