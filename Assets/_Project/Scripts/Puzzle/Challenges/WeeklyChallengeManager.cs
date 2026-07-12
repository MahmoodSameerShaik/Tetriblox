using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Puzzle.Triggers;
using Tetriblox.Services;
using Tetriblox.Services.Save;

namespace Tetriblox.Puzzle.Challenges
{
    /// <summary>Fires when the active weekly challenge's target is reached.</summary>
    public class WeeklyChallengeCompletedEvent : IEvent
    {
        public string ChallengeId { get; }
        public WeeklyChallengeCompletedEvent(string challengeId) => ChallengeId = challengeId;
    }

    /// <summary>
    /// Generates one deterministic weekly challenge and tracks its progress. Same shape as
    /// DailyChallengeManager, longer-horizon targets, separate catalog.
    /// </summary>
    public class WeeklyChallengeManager
    {
        private readonly ISaveService _saveService;
        private readonly RewardService _rewardService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly IAnalyticsService _analytics;
        private readonly List<ChallengeDefinition> _catalog = new();

        public WeeklyChallengeManager(ISaveService saveService, RewardService rewardService, IEventBus eventBus, ITetribloxLogger logger, IAnalyticsService analytics)
        {
            _saveService = saveService;
            _rewardService = rewardService;
            _eventBus = eventBus;
            _logger = logger;
            _analytics = analytics;

            LoadCatalog();
            RefreshIfNeeded();

            _eventBus.Subscribe<DestroyObstacleObjectiveEvent>(OnObstacleDestroyed);
            _eventBus.Subscribe<CollectiblePickedEvent>(OnCollectiblePicked);
        }

        private void LoadCatalog()
        {
            TextAsset asset = Resources.Load<TextAsset>("Challenges/weekly_challenges");
            if (asset != null)
            {
                try
                {
                    var data = JsonUtility.FromJson<ChallengeCatalogSchema>(asset.text);
                    if (data?.Challenges != null)
                    {
                        _catalog.AddRange(data.Challenges);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogException(ex, "Failed to load weekly_challenges.json", "WEEKLY_CHALLENGE");
                }
            }

            if (_catalog.Count == 0)
            {
                _catalog.Add(new ChallengeDefinition { Id = "weekly_complete_40_levels", Description = "Complete 40 levels", ChallengeType = "CompleteLevels", TargetValue = 40, RewardType = "Chest", RewardAmount = 1, RewardItemId = "Gold" });
                _catalog.Add(new ChallengeDefinition { Id = "weekly_earn_90_stars", Description = "Earn 90 stars", ChallengeType = "EarnStars", TargetValue = 90, RewardType = "Gems", RewardAmount = 20 });
                _catalog.Add(new ChallengeDefinition { Id = "weekly_destroy_250_obstacles", Description = "Destroy 250 obstacles", ChallengeType = "DestroyObstacles", TargetValue = 250, RewardType = "Coins", RewardAmount = 1000 });
            }
        }

        public IReadOnlyList<ChallengeDefinition> GetCatalog() => _catalog;

        /// <summary>Test-only: adds a definition directly without going through JSON loading.</summary>
        public void RegisterForTests(ChallengeDefinition definition) => _catalog.Add(definition);

        public ChallengeDefinition? GetDefinition(string id) => _catalog.Find(c => c.Id == id);

        public ChallengeDefinition? GetActiveChallenge() => GetDefinition(_saveService.CurrentSaveData.Challenges.CurrentWeeklyChallengeId);

        /// <summary>Safe to call repeatedly - cheap week-bucket check when nothing needs to change.</summary>
        public void RefreshIfNeeded(bool force = false)
        {
            if (_catalog.Count == 0) return;

            var challenges = _saveService.CurrentSaveData.Challenges;
            DateTime nowUtc = DateTime.UtcNow;

            bool needsRefresh = force || string.IsNullOrEmpty(challenges.CurrentWeeklyChallengeId)
                || DateTimeUtility.IsNewWeekBucket(challenges.LastWeeklyChallengeDate, nowUtc);
            if (!needsRefresh) return;

            ChallengeDefinition selected = SelectChallengeForWeek(nowUtc.Date, _catalog);
            challenges.CurrentWeeklyChallengeId = selected.Id;
            challenges.WeeklyProgress = 0;
            challenges.WeeklyCompleted = false;
            challenges.WeeklyRewardClaimed = false;
            challenges.LastWeeklyChallengeDate = nowUtc.ToString("o");
            _saveService.Save();

            _logger.Log(LogSeverity.Info, $"Weekly challenge refreshed: {selected.Id} ({selected.Description})", "WEEKLY_CHALLENGE");
        }

        /// <summary>Pure, testable: the same UTC date's week bucket and catalog always yield the same challenge.</summary>
        public static ChallengeDefinition SelectChallengeForWeek(DateTime utcDate, IReadOnlyList<ChallengeDefinition> catalog)
        {
            int seed = DateTimeUtility.GetWeekBucket(utcDate);
            var rng = new System.Random(seed);
            return catalog[rng.Next(catalog.Count)];
        }

        public void UpdateProgress(string challengeType, int delta)
        {
            var challenges = _saveService.CurrentSaveData.Challenges;
            if (challenges.WeeklyCompleted) return;

            var def = GetActiveChallenge();
            if (def == null || def.ChallengeType != challengeType) return;

            challenges.WeeklyProgress = Math.Min(challenges.WeeklyProgress + delta, def.TargetValue);
            if (challenges.WeeklyProgress >= def.TargetValue)
            {
                challenges.WeeklyCompleted = true;
                _logger.Log(LogSeverity.Info, $"Weekly challenge completed: {def.Id}", "WEEKLY_CHALLENGE");
                _eventBus.Publish(new WeeklyChallengeCompletedEvent(def.Id));
                _analytics.LogEvent("challenge_completed", new Dictionary<string, object> { { "challenge_id", def.Id }, { "type", "Weekly" } });
            }
            _saveService.Save();
        }

        private void OnObstacleDestroyed(DestroyObstacleObjectiveEvent evt)
        {
            var def = GetActiveChallenge();
            if (def == null || def.ChallengeType != "DestroyObstacles") return;
            if (!string.IsNullOrEmpty(def.TargetItem) && def.TargetItem != evt.ObstacleType) return;
            UpdateProgress("DestroyObstacles", 1);
        }

        private void OnCollectiblePicked(CollectiblePickedEvent evt)
        {
            var def = GetActiveChallenge();
            if (def == null || def.ChallengeType != "CollectItems") return;
            if (!string.IsNullOrEmpty(def.TargetItem) && def.TargetItem != evt.CollectibleId) return;
            UpdateProgress("CollectItems", 1);
        }

        /// <summary>
        /// Called directly by GameController.OnVictoryEvent (mirrors DailyChallengeManager's
        /// ReportLevelCompletion) with the stars earned this victory, already computed there via
        /// StarEvaluator.
        /// </summary>
        public void ReportLevelCompletion(int starsEarned)
        {
            var def = GetActiveChallenge();
            if (def == null || _saveService.CurrentSaveData.Challenges.WeeklyCompleted) return;

            switch (def.ChallengeType)
            {
                case "CompleteLevels":
                    UpdateProgress("CompleteLevels", 1);
                    break;
                case "EarnStars":
                    UpdateProgress("EarnStars", starsEarned);
                    break;
            }
        }

        public bool ClaimReward()
        {
            var challenges = _saveService.CurrentSaveData.Challenges;
            if (!challenges.WeeklyCompleted || challenges.WeeklyRewardClaimed) return false;

            var def = GetActiveChallenge();
            if (def == null) return false;

            if (!Enum.TryParse<RewardType>(def.RewardType, out var rewardType))
            {
                _logger.Log(LogSeverity.Warning, $"Weekly challenge '{def.Id}' has unrecognized RewardType '{def.RewardType}'.", "WEEKLY_CHALLENGE");
                return false;
            }

            string rewardId = string.IsNullOrEmpty(def.RewardItemId) ? def.Id : def.RewardItemId;
            challenges.WeeklyRewardClaimed = true;
            _saveService.BeginBatch();
            _saveService.Save();
            _rewardService.GrantReward(rewardType, rewardId, def.RewardAmount, "WeeklyChallenge");
            _saveService.EndBatch();
            return true;
        }
    }
}
