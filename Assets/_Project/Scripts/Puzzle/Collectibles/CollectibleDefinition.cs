using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Puzzle.Collectibles
{
    /// <summary>
    /// Data describing a single collectible type (e.g. a coin pickup, a relic). Loaded from
    /// Resources/Collectibles/collectibles.json, mirroring BoosterDatabase's JSON shape.
    /// </summary>
    [Serializable]
    public class CollectibleDefinition
    {
        public string Id = string.Empty;
        public string SpriteName = string.Empty;

        /// <summary>Matches Tetriblox.Puzzle.Economy.RewardService.RewardType ("Coins"/"Gems"/"XP"/etc.).</summary>
        public string RewardType = "Coins";
        public int RewardAmount = 10;

        public string AnimationName = string.Empty;
        public string PickupSoundName = string.Empty;
    }

    [Serializable]
    internal class CollectibleDatabaseSchema
    {
        public List<CollectibleDefinition> Collectibles = new();
    }

    /// <summary>
    /// Static registry of collectible definitions, loaded once from JSON at first access.
    /// </summary>
    public static class CollectibleRegistry
    {
        private static readonly Dictionary<string, CollectibleDefinition> Definitions = new();
        private static bool _loaded;

        public static CollectibleDefinition? Get(string id)
        {
            EnsureLoaded(null);
            return Definitions.TryGetValue(id, out var def) ? def : null;
        }

        /// <summary>
        /// Loads collectible definitions from Resources/Collectibles/collectibles.json. Safe to call
        /// multiple times; only loads once unless Reset() is called (used by tests).
        /// </summary>
        public static void EnsureLoaded(ITetribloxLogger? logger)
        {
            if (_loaded) return;
            _loaded = true;

            TextAsset asset = Resources.Load<TextAsset>("Collectibles/collectibles");
            if (asset == null)
            {
                logger?.Log(LogSeverity.Warning, "Collectibles/collectibles.json not found in Resources.", "COLLECTIBLES");
                return;
            }

            try
            {
                var schema = JsonUtility.FromJson<CollectibleDatabaseSchema>(asset.text);
                if (schema?.Collectibles != null)
                {
                    foreach (var def in schema.Collectibles)
                    {
                        if (!string.IsNullOrEmpty(def.Id))
                        {
                            Definitions[def.Id] = def;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger?.LogException(ex, "Failed to parse collectibles.json", "COLLECTIBLES");
            }
        }

        /// <summary>Test-only: clears the cached registry so a fresh EnsureLoaded() call reloads it.</summary>
        public static void ResetForTests()
        {
            Definitions.Clear();
            _loaded = false;
        }

        /// <summary>Test/tooling-only: register a definition directly without going through JSON.</summary>
        public static void RegisterForTests(CollectibleDefinition definition)
        {
            Definitions[definition.Id] = definition;
        }
    }
}
