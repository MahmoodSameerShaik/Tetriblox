using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Services.Save;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Infrastructure.Events;

namespace Tetriblox.Puzzle.Economy
{
    [Serializable]
    public class DailyRewardConfig
    {
        public int Day;
        public string RewardType = "Coins"; // Coins, Gems, Booster, Chest
        public string RewardId = string.Empty;
        public int Amount = 100;
    }

    [Serializable]
    public class DailyRewardSchema
    {
        public List<DailyRewardConfig> DailyRewards = new();
    }

    /// <summary>
    /// Event fired when a daily reward is claimed.
    /// </summary>
    public class DailyRewardClaimedEvent : IEvent
    {
        public int Day { get; }
        public string RewardType { get; }
        public int Amount { get; }

        public DailyRewardClaimedEvent(int day, string type, int amount)
        {
            Day = day;
            RewardType = type;
            Amount = amount;
        }
    }

    /// <summary>
    /// Manages 7-day login progression logic and awards streak catchups.
    /// </summary>
    public class DailyRewardManager
    {
        private readonly ISaveService _saveService;
        private readonly RewardService _rewardService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly List<DailyRewardConfig> _rewards = new();

        public DailyRewardManager(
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
                    var data = JsonUtility.FromJson<DailyRewardSchema>(asset.text);
                    if (data?.DailyRewards != null && data.DailyRewards.Count > 0)
                    {
                        _rewards.AddRange(data.DailyRewards);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogException(ex, "Failed to parse DailyRewards from economy.json", "DAILY_REWARDS");
                }
            }

            // Fallback definitions if empty
            if (_rewards.Count == 0)
            {
                _rewards.Add(new DailyRewardConfig { Day = 1, RewardType = "Coins", Amount = 150 });
                _rewards.Add(new DailyRewardConfig { Day = 2, RewardType = "Booster", RewardId = "Undo", Amount = 1 });
                _rewards.Add(new DailyRewardConfig { Day = 3, RewardType = "Coins", Amount = 300 });
                _rewards.Add(new DailyRewardConfig { Day = 4, RewardType = "Booster", RewardId = "Bomb", Amount = 1 });
                _rewards.Add(new DailyRewardConfig { Day = 5, RewardType = "Gems", Amount = 10 });
                _rewards.Add(new DailyRewardConfig { Day = 6, RewardType = "Booster", RewardId = "Hammer", Amount = 1 });
                _rewards.Add(new DailyRewardConfig { Day = 7, RewardType = "Chest", RewardId = "Legendary", Amount = 1 });
            }
        }

        public IReadOnlyList<DailyRewardConfig> GetRewardCatalog() => _rewards;

        public bool CanClaimDailyReward()
        {
            var saveData = _saveService.CurrentSaveData;
            string lastClaimStr = saveData.Inventory.LastDailyClaimDate;

            if (string.IsNullOrEmpty(lastClaimStr))
            {
                return true;
            }

            if (DateTime.TryParse(lastClaimStr, out var lastClaimTime))
            {
                // Check if they are on different calendar days in local time
                var lastLocal = lastClaimTime.ToLocalTime();
                var nowLocal = DateTime.UtcNow.ToLocalTime();
                return nowLocal.Date > lastLocal.Date;
            }

            return true;
        }

        public bool ClaimDailyReward(out DailyRewardConfig? claimedConfig)
        {
            claimedConfig = null;
            if (!CanClaimDailyReward())
            {
                _logger.Log(LogSeverity.Warning, "Daily reward already claimed today.", "DAILY_REWARDS");
                return false;
            }

            var saveData = _saveService.CurrentSaveData;
            string lastClaimStr = saveData.Inventory.LastDailyClaimDate;

            // Evaluate streak resetting
            if (!string.IsNullOrEmpty(lastClaimStr) && DateTime.TryParse(lastClaimStr, out var lastClaimTime))
            {
                var diff = DateTime.UtcNow - lastClaimTime;
                if (diff.TotalHours >= 48)
                {
                    // Streak broken! Reset to Day 1
                    saveData.Inventory.DailyLoginStreak = 0;
                    _logger.Log(LogSeverity.Info, "Absence exceeded 48 hours. Daily streak reset to Day 1.", "DAILY_REWARDS");
                }
            }

            int claimDayIndex = saveData.Inventory.DailyLoginStreak % 7;
            claimedConfig = _rewards[claimDayIndex];

            // Parse RewardType
            RewardType rType = RewardType.Coins;
            if (Enum.TryParse<RewardType>(claimedConfig.RewardType, true, out var parsedType))
            {
                rType = parsedType;
            }
            else if (claimedConfig.RewardType.Equals("Gems", StringComparison.OrdinalIgnoreCase))
            {
                rType = RewardType.Gems;
            }

            // Disburse reward
            _rewardService.GrantReward(rType, claimedConfig.RewardId, claimedConfig.Amount, $"DailyClaim_Day{claimedConfig.Day}");

            // Update save progression
            saveData.Inventory.DailyLoginStreak++;
            saveData.Inventory.LastDailyClaimDate = DateTime.UtcNow.ToString("o");
            _saveService.Save();

            _eventBus.Publish(new DailyRewardClaimedEvent(claimedConfig.Day, claimedConfig.RewardType, claimedConfig.Amount));
            return true;
        }
    }
}
