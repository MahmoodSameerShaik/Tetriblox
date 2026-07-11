using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Puzzle.Levels
{
    /// <summary>
    /// Upgrades legacy world configurations to support the current schema.
    /// </summary>
    public class WorldMigrator
    {
        private readonly ITetribloxLogger _logger;
        public const int CurrentWorldVersion = 1;

        public WorldMigrator(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Performs structural schema upgrades on the world definition.
        /// </summary>
        public void Migrate(WorldDefinition world)
        {
            if (world.Version >= CurrentWorldVersion) return;

            _logger.Log(LogSeverity.Info, $"Migrating world '{world.WorldId}' from version {world.Version} to {CurrentWorldVersion}", "WORLD_MIGRATOR");

            while (world.Version < CurrentWorldVersion)
            {
                int next = world.Version + 1;
                ApplyMigration(world, world.Version, next);
                world.Version = next;
            }
        }

        private void ApplyMigration(WorldDefinition world, int from, int to)
        {
            _logger.Log(LogSeverity.Verbose, $"Applying world migration step {from} -> {to}", "WORLD_MIGRATOR");
            // Perform schema updates here if needed
        }
    }

    /// <summary>
    /// Loads and manages world configurations from JSON definitions in resources.
    /// </summary>
    public class WorldLoader
    {
        private const int MaxConsecutiveMisses = 3;
        private const int MaxWorldsToProbe = 100;

        private readonly ITetribloxLogger _logger;
        private readonly WorldMigrator _migrator;
        private readonly Dictionary<string, WorldDefinition> _worlds = new();

        public WorldLoader(ITetribloxLogger logger)
        {
            _logger = logger;
            _migrator = new WorldMigrator(logger);
            LoadAllWorlds();
        }

        private void LoadAllWorlds()
        {
            _worlds.Clear();

            // Worlds are discovered by probing the sequential Worlds/world_{i} naming convention
            // rather than a hardcoded count, so adding a new world JSON needs no code changes.
            int consecutiveMisses = 0;
            for (int i = 1; i <= MaxWorldsToProbe && consecutiveMisses < MaxConsecutiveMisses; i++)
            {
                string path = $"Worlds/world_{i}";
                TextAsset worldAsset = Resources.Load<TextAsset>(path);
                if (worldAsset != null)
                {
                    consecutiveMisses = 0;
                    try
                    {
                        WorldDefinition world = JsonUtility.FromJson<WorldDefinition>(worldAsset.text);
                        if (world != null && !string.IsNullOrEmpty(world.WorldId))
                        {
                            _migrator.Migrate(world);
                            _worlds[world.WorldId] = world;
                            _logger.Log(LogSeverity.Info, $"Loaded World Definition: {world.WorldId} ({world.WorldName})", "WORLD_LOADER");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogException(ex, $"Failed to parse world asset: {path}", "WORLD_LOADER");
                    }
                }
                else
                {
                    consecutiveMisses++;
                    _logger.Log(LogSeverity.Verbose, $"World config {path} not found in Resources.", "WORLD_LOADER");
                }
            }
        }

        public WorldDefinition? GetWorld(string worldId)
        {
            if (_worlds.TryGetValue(worldId, out var world))
            {
                return world;
            }
            return null;
        }

        public WorldDefinition? FindWorldForLevel(string levelId)
        {
            foreach (var world in _worlds.Values)
            {
                if (world.LevelIds.Contains(levelId))
                {
                    return world;
                }
            }
            return null;
        }

        public IEnumerable<WorldDefinition> GetAllWorlds()
        {
            return _worlds.Values;
        }

        /// <summary>
        /// Total number of successfully loaded worlds - the single source of truth for any
        /// UI/logic that previously hardcoded a world count.
        /// </summary>
        public int WorldCount => _worlds.Count;
    }
}
