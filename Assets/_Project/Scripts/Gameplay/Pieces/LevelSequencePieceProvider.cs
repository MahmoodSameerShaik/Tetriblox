using System;
using System.Collections.Generic;

namespace Tetriblox.Gameplay.Pieces
{
    /// <summary>
    /// Feeds pieces in a predefined order specified by level JSON configuration.
    /// Cycles the sequence indefinitely or falls back if sequence is exhausted or empty.
    /// </summary>
    public class LevelSequencePieceProvider : IPieceProvider
    {
        private readonly List<TetrominoType> _sequence = new();
        private readonly IPieceProvider _fallbackProvider;
        private int _index = 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="LevelSequencePieceProvider"/> class.
        /// </summary>
        /// <param name="sequence">Predefined queue list.</param>
        /// <param name="fallbackProvider">Provider to request blocks from if sequence is empty.</param>
        public LevelSequencePieceProvider(IEnumerable<TetrominoType> sequence, IPieceProvider fallbackProvider)
        {
            if (sequence != null)
            {
                _sequence.AddRange(sequence);
            }
            _fallbackProvider = fallbackProvider;
            Reset();
        }

        /// <inheritdoc />
        public TetrominoType NextPiece()
        {
            if (_sequence.Count == 0)
            {
                return _fallbackProvider.NextPiece();
            }

            TetrominoType next = _sequence[_index];
            _index = (_index + 1) % _sequence.Count; // Cycle sequence
            return next;
        }

        /// <inheritdoc />
        public IReadOnlyList<TetrominoType> PeekQueue(int count)
        {
            if (_sequence.Count == 0)
            {
                return _fallbackProvider.PeekQueue(count);
            }

            List<TetrominoType> peekList = new(count);
            int tempIndex = _index;
            for (int i = 0; i < count; i++)
            {
                peekList.Add(_sequence[tempIndex]);
                tempIndex = (tempIndex + 1) % _sequence.Count;
            }
            return peekList;
        }

        /// <inheritdoc />
        public void Reset()
        {
            _index = 0;
            _fallbackProvider.Reset();
        }
    }
}
