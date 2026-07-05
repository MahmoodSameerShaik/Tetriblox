using System;
using System.Collections.Generic;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Puzzle.Levels
{
    /// <summary>
    /// Loads level configurations from file paths or databases and maps piece sequences.
    /// </summary>
    public class LevelLoader
    {
        private readonly ITetribloxLogger _logger;
        private readonly LevelParser _parser;

        public LevelLoader(ITetribloxLogger logger)
        {
            _logger = logger;
            _parser = new LevelParser(logger);
        }

        /// <summary>
        /// Reads level configuration text files and parses them into usable definitions.
        /// </summary>
        /// <param name="levelJsonContent">Raw text JSON from files/resources.</param>
        /// <returns>A loaded level config, or null if failed.</returns>
        public LevelDefinition? LoadLevel(string levelJsonContent)
        {
            _logger.Log(LogSeverity.Info, "Loading level JSON content.", "LEVEL_LOADER");
            return _parser.Parse(levelJsonContent);
        }

        /// <summary>
        /// Maps a list of string piece letters (e.g., "I", "T", "Z") to a sequence of TetrominoType.
        /// </summary>
        public List<TetrominoType> ConvertPieceSequence(List<string> sequence)
        {
            List<TetrominoType> mappedSequence = new();
            if (sequence == null) return mappedSequence;

            foreach (string pieceStr in sequence)
            {
                if (Enum.TryParse<TetrominoType>(pieceStr.ToUpper(), out var type))
                {
                    mappedSequence.Add(type);
                }
                else
                {
                    _logger.Log(LogSeverity.Warning, $"Failed to parse piece type: {pieceStr}", "LEVEL_LOADER");
                }
            }
            return mappedSequence;
        }
    }
}
