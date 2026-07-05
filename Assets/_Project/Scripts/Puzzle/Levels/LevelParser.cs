using System;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Puzzle.Levels
{
    /// <summary>
    /// Upgrades legacy level configurations to support the current puzzle schema.
    /// </summary>
    public class LevelMigrator
    {
        private readonly ITetribloxLogger _logger;
        public const int CurrentLevelVersion = 1;

        public LevelMigrator(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Performs structural schema upgrades on the level definition.
        /// </summary>
        public void Migrate(LevelDefinition level)
        {
            if (level.Version >= CurrentLevelVersion) return;

            _logger.Log(LogSeverity.Info, $"Migrating level '{level.Id}' from version {level.Version} to {CurrentLevelVersion}", "LEVEL_MIGRATOR");

            // Migration step template
            while (level.Version < CurrentLevelVersion)
            {
                int next = level.Version + 1;
                ApplyMigration(level, level.Version, next);
                level.Version = next;
            }
        }

        private void ApplyMigration(LevelDefinition level, int from, int to)
        {
            _logger.Log(LogSeverity.Verbose, $"Applying level migration step {from} -> {to}", "LEVEL_MIGRATOR");
            // Perform schema updates here if needed
        }
    }

    /// <summary>
    /// Parses level definition structures from JSON data.
    /// </summary>
    public class LevelParser
    {
        private readonly ITetribloxLogger _logger;
        private readonly LevelMigrator _migrator;

        public LevelParser(ITetribloxLogger logger)
        {
            _logger = logger;
            _migrator = new LevelMigrator(logger);
        }

        /// <summary>
        /// De-serializes level definitions from JSON text format, applying structural upgrades.
        /// </summary>
        /// <param name="json">JSON format text representation.</param>
        /// <returns>A validated LevelDefinition instance, or null if loading failed.</returns>
        public LevelDefinition? Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                _logger.Log(LogSeverity.Error, "Empty JSON string passed to LevelParser.", "LEVEL_PARSER");
                return null;
            }

            try
            {
                LevelDefinition level = JsonUtility.FromJson<LevelDefinition>(json);
                if (level == null || string.IsNullOrEmpty(level.Id))
                {
                    _logger.Log(LogSeverity.Error, "Parsed level has invalid metadata or ID.", "LEVEL_PARSER");
                    return null;
                }

                _migrator.Migrate(level);
                return level;
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to parse Level JSON string.", "LEVEL_PARSER");
                return null;
            }
        }
    }
}
