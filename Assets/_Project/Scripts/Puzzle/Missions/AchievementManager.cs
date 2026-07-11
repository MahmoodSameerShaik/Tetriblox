using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Services.Save;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Infrastructure.Events;

namespace Tetriblox.Puzzle.Missions
{
    [Serializable]
    public class AchievementDefinition
    {
        public string AchievementId = string.Empty;
        public string Title = string.Empty;
        public string Description = string.Empty;
        public string TriggerType = string.Empty; // Lines, Wins, Played, Boosters, Stars, Perfects
        public int TargetValue = 10;
        public int RewardCoins = 100;
        public int RewardXp = 20;
    }

    /// <summary>
    /// Event fired when an achievement is completed.
    /// </summary>
    public class AchievementUnlockedEvent : IEvent
    {
        public AchievementDefinition Definition { get; }

        public AchievementUnlockedEvent(AchievementDefinition def)
        {
            Definition = def;
        }
    }

    /// <summary>
    /// Handles achievement validation and unlock checking based on game statistics.
    /// </summary>
    public class AchievementManager
    {
        private readonly ISaveService _saveService;
        private readonly RewardService _rewardService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly List<AchievementDefinition> _definitions = new();

        public AchievementManager(
            ISaveService saveService,
            RewardService rewardService,
            IEventBus eventBus,
            ITetribloxLogger logger)
        {
            _saveService = saveService;
            _rewardService = rewardService;
            _eventBus = eventBus;
            _logger = logger;
            LoadDefinitions();

            // Subscribe to victory event to check progress immediately
            _eventBus.Subscribe<VictoryEvent>(OnVictory);
        }

        private void LoadDefinitions()
        {
            // Defined achievements
            _definitions.Add(new AchievementDefinition
            {
                AchievementId = "ach_first_line",
                Title = "First Line",
                Description = "Clear your first line",
                TriggerType = "Lines",
                TargetValue = 1,
                RewardCoins = 50,
                RewardXp = 10
            });
            _definitions.Add(new AchievementDefinition
            {
                AchievementId = "ach_lines_100",
                Title = "Centurion Clears",
                Description = "Clear 100 lines total",
                TriggerType = "Lines",
                TargetValue = 100,
                RewardCoins = 250,
                RewardXp = 50
            });
            _definitions.Add(new AchievementDefinition
            {
                AchievementId = "ach_win_10",
                Title = "Puzzle Novice",
                Description = "Win 10 levels",
                TriggerType = "Wins",
                TargetValue = 10,
                RewardCoins = 300,
                RewardXp = 60
            });
            _definitions.Add(new AchievementDefinition
            {
                AchievementId = "ach_stars_50",
                Title = "Star Collector",
                Description = "Earn 50 Stars total",
                TriggerType = "Stars",
                TargetValue = 50,
                RewardCoins = 400,
                RewardXp = 80
            });
            _definitions.Add(new AchievementDefinition
            {
                AchievementId = "ach_boosters_25",
                Title = "Utility Master",
                Description = "Use boosters 25 times",
                TriggerType = "Boosters",
                TargetValue = 25,
                RewardCoins = 200,
                RewardXp = 40
            });
        }

        public IReadOnlyList<AchievementDefinition> GetDefinitions() => _definitions;

        private void OnVictory(VictoryEvent evt)
        {
            CheckAchievementsProgression();
        }

        public void CheckAchievementsProgression()
        {
            var saveData = _saveService.CurrentSaveData;
            var stats = saveData.Statistics;

            foreach (var def in _definitions)
            {
                // Find or create record
                var rec = saveData.Achievements.Find(a => a.AchievementId == def.AchievementId);
                if (rec == null)
                {
                    rec = new PlayerAchievementRecord { AchievementId = def.AchievementId };
                    saveData.Achievements.Add(rec);
                }

                if (rec.Unlocked) continue;

                // Evaluate progress from statistics
                int currentVal = def.TriggerType switch
                {
                    "Lines" => stats.TotalLinesCleared,
                    "Wins" => stats.TotalLevelsWon,
                    "Played" => stats.TotalLevelsPlayed,
                    "Stars" => stats.TotalStars,
                    "Perfects" => stats.PerfectWins,
                    "Boosters" => stats.BombsUsed + stats.HammerUsed + stats.HintsUsed + stats.UndoUsed,
                    _ => 0
                };

                rec.Progress = currentVal;

                if (rec.Progress >= def.TargetValue)
                {
                    rec.Unlocked = true;
                    rec.UnlockedTime = DateTime.UtcNow.ToString("o");

                    _logger.Log(LogSeverity.Info, $"Achievement Unlocked: {def.Title}", "ACHIEVEMENTS");

                    // Disburse rewards
                    _rewardService.GrantReward(RewardType.Coins, "", def.RewardCoins, $"Achievement_{def.AchievementId}");
                    _rewardService.GrantReward(RewardType.XP, "", def.RewardXp, $"Achievement_{def.AchievementId}");

                    _eventBus.Publish(new AchievementUnlockedEvent(def));
                }
            }

            _saveService.Save();
        }
    }
}
