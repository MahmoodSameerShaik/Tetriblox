using System;
using UnityEngine;
using Tetriblox.Services.Save;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Services;

namespace Tetriblox.Puzzle.Economy
{
    public class WelcomeBackEvent : IEvent
    {
        public int ElapsedHours { get; }
        public int CoinsRewarded { get; }

        public WelcomeBackEvent(int elapsedHours, int coinsRewarded)
        {
            ElapsedHours = elapsedHours;
            CoinsRewarded = coinsRewarded;
        }
    }

    /// <summary>
    /// Detects player absence duration and grants welcome back offline gifts.
    /// </summary>
    public class WelcomeBackService
    {
        private readonly ISaveService _saveService;
        private readonly RewardService _rewardService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;

        public WelcomeBackService(
            ISaveService saveService,
            RewardService _rewardService,
            IEventBus eventBus,
            ITetribloxLogger logger)
        {
            _saveService = saveService;
            this._rewardService = _rewardService;
            _eventBus = eventBus;
            _logger = logger;
        }

        public void CheckWelcomeBack()
        {
            var saveData = _saveService.CurrentSaveData;
            string lastClaimDateStr = saveData.Inventory.LastOfflineRewardClaimDate;

            if (string.IsNullOrEmpty(lastClaimDateStr))
            {
                // First-time load, set date to today and return
                saveData.Inventory.LastOfflineRewardClaimDate = DateTime.UtcNow.ToString("o");
                _saveService.Save();
                return;
            }

            if (DateTime.TryParse(lastClaimDateStr, out var lastClaimDate))
            {
                var elapsed = DateTime.UtcNow - lastClaimDate;
                int elapsedHours = (int)elapsed.TotalHours;

                if (elapsedHours >= 24)
                {
                    // Calculate offline coin reward: e.g. 10 coins per hour, capped at 250 coins
                    int coinsToReward = Mathf.Min(elapsedHours * 10, 250);
                    _logger.Log(LogSeverity.Info, $"Welcome Back! Player was absent for {elapsedHours} hours. Awarding {coinsToReward} coins.", "OFFLINE_REWARD");

                    _rewardService.GrantReward(RewardType.Coins, "", coinsToReward, "WelcomeBack");
                    
                    // Mark last claim date as now
                    saveData.Inventory.LastOfflineRewardClaimDate = DateTime.UtcNow.ToString("o");
                    _saveService.Save();

                    _eventBus.Publish(new WelcomeBackEvent(elapsedHours, coinsToReward));
                }
            }
        }
    }
}
