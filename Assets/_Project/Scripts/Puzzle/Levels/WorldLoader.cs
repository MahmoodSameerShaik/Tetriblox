using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Puzzle.Levels
{
    /// <summary>
    /// Loads and manages world configurations from JSON definitions in resources.
    /// </summary>
    public class WorldLoader
    {
        private readonly ITetribloxLogger _logger;
        private readonly Dictionary<string, WorldDefinition> _worlds = new();

        public WorldLoader(ITetribloxLogger logger)
        {
            _logger = logger;
            LoadAllWorlds();
        }

        private void LoadAllWorlds()
        {
            _worlds.Clear();
            // Load world_1 to world_5
            for (int i = 1; i <= 5; i++)
            {
                string path = $"Worlds/world_{i}";
                TextAsset worldAsset = Resources.Load<TextAsset>(path);
                if (worldAsset != null)
                {
                    try
                    {
                        WorldDefinition world = JsonUtility.FromJson<WorldDefinition>(worldAsset.text);
                        if (world != null && !string.IsNullOrEmpty(world.WorldId))
                        {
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
                    _logger.Log(LogSeverity.Warning, $"World config {path} not found in Resources.", "WORLD_LOADER");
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
    }
}
