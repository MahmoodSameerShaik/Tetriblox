using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.Bosses;
using Tetriblox.Services.Save;

namespace Tetriblox.Puzzle.Statistics
{
    /// <summary>
    /// Tracks the Sprint 11 statistics that need real event wiring rather than being purely
    /// derived at display time (BossWins, PerfectClears, FastestLevelCompletionSeconds). The
    /// remaining brief-requested stats (Longest Combo, Average Stars, Favorite Booster, Favorite
    /// World) are computed inline in StatisticsPresenter from data that already exists - see the
    /// Sprint 11 Phase 1 plan for why storing them redundantly here would just risk drift.
    /// </summary>
    public class PlayerStatisticsTracker
    {
        private readonly ISaveService _saveService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;

        public PlayerStatisticsTracker(ISaveService saveService, IEventBus eventBus, ITetribloxLogger logger)
        {
            _saveService = saveService;
            _eventBus = eventBus;
            _logger = logger;

            _eventBus.Subscribe<BossDefeatedEvent>(OnBossDefeated);
        }

        private void OnBossDefeated(BossDefeatedEvent evt)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            stats.BossWins++;
            _saveService.Save();
            _logger.Log(LogSeverity.Info, $"Boss win recorded ({evt.BossType}). Total boss wins: {stats.BossWins}.", "STATISTICS");
        }

        /// <summary>
        /// Called directly by GameController.OnVictoryEvent (mirrors DailyChallengeManager's/
        /// WeeklyChallengeManager's ReportLevelCompletion) with session data the deterministic
        /// Puzzle-layer simulation has no access to.
        /// </summary>
        public void ReportLevelCompletion(float elapsedSeconds, bool boardFullyCleared)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            bool changed = false;

            if (elapsedSeconds > 0f && (stats.FastestLevelCompletionSeconds < 0f || elapsedSeconds < stats.FastestLevelCompletionSeconds))
            {
                stats.FastestLevelCompletionSeconds = elapsedSeconds;
                changed = true;
            }

            if (boardFullyCleared)
            {
                stats.PerfectClears++;
                changed = true;
            }

            if (changed)
            {
                _saveService.Save();
            }
        }
    }
}
