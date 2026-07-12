using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Services;
using Tetriblox.Services.Save;

namespace Tetriblox.Puzzle.Challenges
{
    /// <summary>Fires when the active daily challenge's target is reached.</summary>
    public class DailyChallengeCompletedEvent : IEvent
    {
        public string ChallengeId { get; }
        public DailyChallengeCompletedEvent(string challengeId) => ChallengeId = challengeId;
    }

    /// <summary>
    /// Generates one deterministic daily challenge and tracks its progress. Reuses
    /// Missions.MissionManager's proven shape (JSON catalog, day-gated refresh, RewardService
    /// disbursement) but fixes the two things the brief requires that MissionManager doesn't do:
    /// selection is deterministic by date (not UnityEngine.Random), and exactly one challenge is
    /// active at a time (not a batch of 3).
    /// </summary>
    public class DailyChallengeManager
    {
        private readonly ISaveService _saveService;
        private readonly RewardService _rewardService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly IAnalyticsService _analytics;
        private readonly List<ChallengeDefinition> _catalog = new();

        public DailyChallengeManager(ISaveService saveService, RewardService rewardService, IEventBus eventBus, ITetribloxLogger logger, IAnalyticsService analytics)
        {
            _saveService = saveService;
            _rewardService = rewardService;
            _eventBus = eventBus;
            _logger = logger;
            _analytics = analytics;

            LoadCatalog();
            RefreshIfNeeded();

            _eventBus.Subscribe<LineClearedEvent>(OnLineCleared);
            _eventBus.Subscribe<DestroyObstacleObjectiveEvent>(OnObstacleDestroyed);
        }

        private void LoadCatalog()
        {
            TextAsset asset = Resources.Load<TextAsset>("Challenges/daily_challenges");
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
                    _logger.LogException(ex, "Failed to load daily_challenges.json", "DAILY_CHALLENGE");
                }
            }

            if (_catalog.Count == 0)
            {
                _catalog.Add(new ChallengeDefinition { Id = "daily_clear_15_lines", Description = "Clear 15 lines", ChallengeType = "ClearLines", TargetValue = 15, RewardType = "Coins", RewardAmount = 150 });
                _catalog.Add(new ChallengeDefinition { Id = "daily_reach_score_5000", Description = "Score 5000 points in one level", ChallengeType = "ReachScore", TargetValue = 5000, RewardType = "Coins", RewardAmount = 200 });
                _catalog.Add(new ChallengeDefinition { Id = "daily_win_no_boosters", Description = "Win a level without using boosters", ChallengeType = "WinWithoutBoosters", TargetValue = 1, RewardType = "XP", RewardAmount = 50 });
            }
        }

        public IReadOnlyList<ChallengeDefinition> GetCatalog() => _catalog;

        /// <summary>Test-only: adds a definition directly without going through JSON loading.</summary>
        public void RegisterForTests(ChallengeDefinition definition) => _catalog.Add(definition);

        public ChallengeDefinition? GetDefinition(string id) => _catalog.Find(c => c.Id == id);

        public ChallengeDefinition? GetActiveChallenge() => GetDefinition(_saveService.CurrentSaveData.Challenges.CurrentDailyChallengeId);

        /// <summary>
        /// Rotates in a fresh challenge if today hasn't been seen before. Safe to call repeatedly
        /// (e.g. every time the Challenges screen opens) - it's a cheap date check when nothing
        /// needs to change.
        /// </summary>
        public void RefreshIfNeeded(bool force = false)
        {
            if (_catalog.Count == 0) return;

            var challenges = _saveService.CurrentSaveData.Challenges;
            DateTime nowUtc = DateTime.UtcNow;

            bool needsRefresh = force || string.IsNullOrEmpty(challenges.CurrentDailyChallengeId)
                || DateTimeUtility.IsNewCalendarDay(challenges.LastDailyChallengeDate, nowUtc);
            if (!needsRefresh) return;

            ChallengeDefinition selected = SelectChallengeForDate(nowUtc.Date, _catalog);
            challenges.CurrentDailyChallengeId = selected.Id;
            challenges.DailyProgress = 0;
            challenges.DailyCompleted = false;
            challenges.DailyRewardClaimed = false;
            challenges.LastDailyChallengeDate = nowUtc.ToString("o");
            _saveService.Save();

            _logger.Log(LogSeverity.Info, $"Daily challenge refreshed: {selected.Id} ({selected.Description})", "DAILY_CHALLENGE");
        }

        /// <summary>
        /// Pure, independently-testable selection function: the same UTC date and catalog always
        /// yield the same challenge, satisfying the brief's determinism requirement without
        /// touching UnityEngine.Random.
        /// </summary>
        public static ChallengeDefinition SelectChallengeForDate(DateTime utcDate, IReadOnlyList<ChallengeDefinition> catalog)
        {
            int seed = utcDate.Year * 10000 + utcDate.Month * 100 + utcDate.Day;
            var rng = new System.Random(seed);
            return catalog[rng.Next(catalog.Count)];
        }

        private void AddProgress(string challengeType, int delta)
        {
            var challenges = _saveService.CurrentSaveData.Challenges;
            if (challenges.DailyCompleted) return;

            var def = GetActiveChallenge();
            if (def == null || def.ChallengeType != challengeType) return;

            challenges.DailyProgress = Math.Min(challenges.DailyProgress + delta, def.TargetValue);
            if (challenges.DailyProgress >= def.TargetValue)
            {
                challenges.DailyCompleted = true;
                _logger.Log(LogSeverity.Info, $"Daily challenge completed: {def.Id}", "DAILY_CHALLENGE");
                _eventBus.Publish(new DailyChallengeCompletedEvent(def.Id));
                _analytics.LogEvent("challenge_completed", new Dictionary<string, object> { { "challenge_id", def.Id }, { "type", "Daily" } });
            }
            _saveService.Save();
        }

        private void OnLineCleared(LineClearedEvent evt) => AddProgress("ClearLines", evt.RowIndices.Count);

        private void OnObstacleDestroyed(DestroyObstacleObjectiveEvent evt)
        {
            var def = GetActiveChallenge();
            if (def == null || def.ChallengeType != "DestroyObstacle") return;
            if (!string.IsNullOrEmpty(def.TargetItem) && def.TargetItem != evt.ObstacleType) return;
            AddProgress("DestroyObstacle", 1);
        }

        /// <summary>
        /// Called directly by GameController.OnVictoryEvent with session data the deterministic
        /// Puzzle-layer simulation has no access to (real elapsed time, booster usage this
        /// session) - mirrors the existing MissionManager.UpdateMissionProgress call pattern
        /// already used there.
        /// </summary>
        public void ReportLevelCompletion(string levelId, int score, float elapsedSeconds, bool wonWithoutBoosters)
        {
            var def = GetActiveChallenge();
            if (def == null || _saveService.CurrentSaveData.Challenges.DailyCompleted) return;

            switch (def.ChallengeType)
            {
                case "CompleteLevel":
                    if (def.TargetItem == levelId) AddProgress("CompleteLevel", def.TargetValue);
                    break;
                case "ReachScore":
                    if (score >= def.TargetValue) AddProgress("ReachScore", def.TargetValue);
                    break;
                case "WinWithoutBoosters":
                    if (wonWithoutBoosters) AddProgress("WinWithoutBoosters", def.TargetValue);
                    break;
                case "CompleteUnderTime":
                    if (elapsedSeconds <= def.TargetValue) AddProgress("CompleteUnderTime", def.TargetValue);
                    break;
            }
        }

        public bool ClaimReward()
        {
            var challenges = _saveService.CurrentSaveData.Challenges;
            if (!challenges.DailyCompleted || challenges.DailyRewardClaimed) return false;

            var def = GetActiveChallenge();
            if (def == null) return false;

            if (!Enum.TryParse<RewardType>(def.RewardType, out var rewardType))
            {
                _logger.Log(LogSeverity.Warning, $"Daily challenge '{def.Id}' has unrecognized RewardType '{def.RewardType}'.", "DAILY_CHALLENGE");
                return false;
            }

            string rewardId = string.IsNullOrEmpty(def.RewardItemId) ? def.Id : def.RewardItemId;
            challenges.DailyRewardClaimed = true;
            _saveService.BeginBatch();
            _saveService.Save();
            _rewardService.GrantReward(rewardType, rewardId, def.RewardAmount, "DailyChallenge");
            _saveService.EndBatch();
            return true;
        }
    }
}
