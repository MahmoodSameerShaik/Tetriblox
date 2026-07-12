using System;
using UnityEngine;
using Tetriblox.Services;
using Tetriblox.Services.Save;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Puzzle.Boosters;

namespace Tetriblox.Puzzle.Economy
{
    public enum RewardType
    {
        Coins,
        Gems, // represented as Diamonds in UI
        Booster,
        XP,
        Chest
    }

    /// <summary>
    /// Event fired whenever any reward is granted to the player.
    /// Used by popups and toast queues to show visual feedback.
    /// </summary>
    public class RewardGrantedEvent : IEvent
    {
        public RewardType Type { get; }
        public string Id { get; }
        public int Amount { get; }
        public string Source { get; }

        public RewardGrantedEvent(RewardType type, string id, int amount, string source)
        {
            Type = type;
            Id = id;
            Amount = amount;
            Source = source;
        }
    }

    /// <summary>
    /// Event fired when the player levels up.
    /// </summary>
    public class PlayerLevelUpEvent : IEvent
    {
        public int NewLevel { get; }

        public PlayerLevelUpEvent(int newLevel)
        {
            NewLevel = newLevel;
        }
    }

    /// <summary>
    /// Central service to grant coins, gems, boosters, chests, and XP to the player.
    /// </summary>
    public class RewardService
    {
        /// <summary>Upper sanity bound for a single reward grant - no legitimate single reward
        /// (level completion, chest, ad bonus, etc.) should ever reach this, so anything above it
        /// is treated as an invalid/corrupted/malicious call rather than granted as-is.</summary>
        private const int MaxReasonableRewardAmount = 1_000_000;

        private readonly ISaveService _saveService;
        private readonly IInventoryService _inventoryService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;

        public RewardService(ISaveService saveService, IInventoryService inventoryService, IEventBus eventBus, ITetribloxLogger logger)
        {
            _saveService = saveService;
            _inventoryService = inventoryService;
            _eventBus = eventBus;
            _logger = logger;
        }

        public void GrantReward(RewardType type, string id, int amount, string source)
        {
            if (amount <= 0) return;

            if (amount > MaxReasonableRewardAmount)
            {
                _logger.Log(LogSeverity.Warning, $"Rejected reward grant: {type} {id} amount {amount} exceeds sanity bound ({MaxReasonableRewardAmount}). Source: {source}", "REWARDS");
                return;
            }

            var saveData = _saveService.CurrentSaveData;
            _logger.Log(LogSeverity.Info, $"Granting Reward: {type} {id} (x{amount}) from source: {source}", "REWARDS");

            switch (type)
            {
                case RewardType.Coins:
                    saveData.Inventory.Coins += amount;
                    saveData.Inventory.LifetimeCoins += amount;
                    saveData.Statistics.TotalCoins += amount;
                    break;

                case RewardType.Gems:
                    saveData.Inventory.Gems += amount;
                    saveData.Inventory.LifetimeGems += amount;
                    break;

                case RewardType.Booster:
                    // Check if Booster exists or is unlocked
                    _inventoryService.AddBooster(id, amount, source);
                    break;

                case RewardType.Chest:
                    for (int i = 0; i < amount; i++)
                    {
                        saveData.Inventory.OwnedChests.Add(id); // id represents ChestType, e.g., "Gold"
                    }
                    break;

                case RewardType.XP:
                    AddXP(amount);
                    break;
            }

            _saveService.Save();
            _eventBus.Publish(new RewardGrantedEvent(type, id, amount, source));
        }

        private void AddXP(int amount)
        {
            var saveData = _saveService.CurrentSaveData;
            var progress = saveData.Progress;

            progress.PlayerXp += amount;
            while (progress.PlayerXp >= progress.XpNeededForNextLevel)
            {
                progress.PlayerXp -= progress.XpNeededForNextLevel;
                progress.PlayerLevel++;
                
                // Scale XP requirement: e.g. 100, 150, 225, 337...
                progress.XpNeededForNextLevel = Mathf.RoundToInt(progress.XpNeededForNextLevel * 1.5f);

                _logger.Log(LogSeverity.Info, $"PLAYER LEVEL UP! Reached Level {progress.PlayerLevel}", "REWARDS");
                _eventBus.Publish(new PlayerLevelUpEvent(progress.PlayerLevel));
            }
        }
    }
}
