using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Services.Save;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Infrastructure.Events;

namespace Tetriblox.Puzzle.Economy
{
    [Serializable]
    public class BoosterChanceConfig
    {
        public string BoosterId = string.Empty;
        public float Chance = 1.0f;
    }

    [Serializable]
    public class ChestDropConfig
    {
        public string ChestType = string.Empty;
        public int MinCoins = 100;
        public int MaxCoins = 300;
        public int MinGems = 1;
        public int MaxGems = 5;
        public List<BoosterChanceConfig> BoosterChances = new();
    }

    [Serializable]
    public class EconomyDataSchema
    {
        public List<ChestDropConfig> ChestDrops = new();
    }

    public class ChestOpeningResult
    {
        public string ChestType = string.Empty;
        public int CoinsGranted;
        public int GemsGranted;
        public List<string> BoostersGranted = new();
    }

    /// <summary>
    /// Event fired when a chest is opened.
    /// </summary>
    public class ChestOpenedEvent : IEvent
    {
        public ChestOpeningResult Result { get; }

        public ChestOpenedEvent(ChestOpeningResult result)
        {
            Result = result;
        }
    }

    /// <summary>
    /// Manages chest drops loading, opening probability logic, and disburses randomized items.
    /// </summary>
    public class ChestManager
    {
        private readonly ISaveService _saveService;
        private readonly RewardService _rewardService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly Dictionary<string, ChestDropConfig> _chestConfigs = new();

        public ChestManager(
            ISaveService saveService,
            RewardService rewardService,
            IEventBus eventBus,
            ITetribloxLogger logger)
        {
            _saveService = saveService;
            _rewardService = rewardService;
            _eventBus = eventBus;
            _logger = logger;
            LoadConfig();
        }

        private void LoadConfig()
        {
            TextAsset asset = Resources.Load<TextAsset>("Economy/economy");
            if (asset != null)
            {
                try
                {
                    var data = JsonUtility.FromJson<EconomyDataSchema>(asset.text);
                    if (data?.ChestDrops != null)
                    {
                        foreach (var drop in data.ChestDrops)
                        {
                            _chestConfigs[drop.ChestType] = drop;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogException(ex, "Failed to load Chest drops from economy.json", "CHEST_MANAGER");
                }
            }

            // Fallback default definitions if not loaded from json
            EnsureFallback("Bronze", 100, 300, 1, 3);
            EnsureFallback("Silver", 300, 700, 3, 8);
            EnsureFallback("Gold", 700, 1500, 8, 20);
            EnsureFallback("Legendary", 1500, 4000, 20, 60);
        }

        private void EnsureFallback(string type, int minCoins, int maxCoins, int minGems, int maxGems)
        {
            if (!_chestConfigs.ContainsKey(type))
            {
                _chestConfigs[type] = new ChestDropConfig
                {
                    ChestType = type,
                    MinCoins = minCoins,
                    MaxCoins = maxCoins,
                    MinGems = minGems,
                    MaxGems = maxGems
                };
            }
        }

        public ChestOpeningResult? OpenChest(string chestType)
        {
            var saveData = _saveService.CurrentSaveData;
            if (!saveData.Inventory.OwnedChests.Contains(chestType))
            {
                _logger.Log(LogSeverity.Warning, $"Player does not own a {chestType} chest.", "CHEST_MANAGER");
                return null;
            }

            if (!_chestConfigs.TryGetValue(chestType, out var config))
            {
                _logger.Log(LogSeverity.Error, $"Chest config for type {chestType} not found.", "CHEST_MANAGER");
                return null;
            }

            // Deduct chest from inventory
            saveData.Inventory.OwnedChests.Remove(chestType);

            // Roll rewards
            int coins = UnityEngine.Random.Range(config.MinCoins, config.MaxCoins + 1);
            int gems = UnityEngine.Random.Range(config.MinGems, config.MaxGems + 1);
            List<string> boosters = new();

            if (config.BoosterChances != null)
            {
                foreach (var bChance in config.BoosterChances)
                {
                    if (UnityEngine.Random.value <= bChance.Chance)
                    {
                        boosters.Add(bChance.BoosterId);
                    }
                }
            }

            // Grant rewards
            if (coins > 0) _rewardService.GrantReward(RewardType.Coins, "", coins, $"Chest_{chestType}");
            if (gems > 0) _rewardService.GrantReward(RewardType.Gems, "", gems, $"Chest_{chestType}");
            foreach (var bId in boosters)
            {
                _rewardService.GrantReward(RewardType.Booster, bId, 1, $"Chest_{chestType}");
            }

            // Add XP for opening chest
            int xpReward = chestType switch
            {
                "Legendary" => 200,
                "Gold" => 100,
                "Silver" => 50,
                _ => 20
            };
            _rewardService.GrantReward(RewardType.XP, "", xpReward, $"Chest_{chestType}");

            _saveService.Save();

            var result = new ChestOpeningResult
            {
                ChestType = chestType,
                CoinsGranted = coins,
                GemsGranted = gems,
                BoostersGranted = boosters
            };

            _eventBus.Publish(new ChestOpenedEvent(result));
            return result;
        }
    }
}
