using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services.Save;

namespace Tetriblox.Puzzle
{
    /// <summary>
    /// Tracks achievements by listening to EventBus gameplay milestones.
    /// Mutates stats in player save data without direct engine coupling.
    /// </summary>
    public class AchievementsManager
    {
        private readonly IEventBus _eventBus;
        private readonly ISaveService _saveService;
        private readonly ITetribloxLogger _logger;

        public AchievementsManager(IEventBus eventBus, ISaveService save, ITetribloxLogger logger)
        {
            _eventBus = eventBus;
            _saveService = save;
            _logger = logger;

            _eventBus.Subscribe<LineClearedEvent>(OnLinesCleared);
            _eventBus.Subscribe<VictoryEvent>(OnVictory);
        }

        public void Dispose()
        {
            _eventBus.Unsubscribe<LineClearedEvent>(OnLinesCleared);
            _eventBus.Unsubscribe<VictoryEvent>(OnVictory);
        }

        private void OnLinesCleared(LineClearedEvent evt)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            stats.TotalLinesCleared += evt.RowIndices.Count;

            _logger.Log(LogSeverity.Verbose, $"Achievement check: Total Lines Cleared = {stats.TotalLinesCleared}", "ACHIEVEMENTS");

            // Evaluate milestones
            if (stats.TotalLinesCleared >= 10 && stats.TotalLinesCleared - evt.RowIndices.Count < 10)
            {
                UnlockAchievement("Clear_10_Lines");
            }
            if (stats.TotalLinesCleared >= 100 && stats.TotalLinesCleared - evt.RowIndices.Count < 100)
            {
                UnlockAchievement("Clear_100_Lines");
            }
        }

        private void OnVictory(VictoryEvent evt)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            stats.TotalLevelsWon++;

            _logger.Log(LogSeverity.Verbose, $"Achievement check: Total Levels Won = {stats.TotalLevelsWon}", "ACHIEVEMENTS");

            if (stats.TotalLevelsWon >= 1 && stats.TotalLevelsWon - 1 < 1)
            {
                UnlockAchievement("First_Win");
            }
        }

        private void UnlockAchievement(string achievementId)
        {
            _logger.Log(LogSeverity.Info, $"[ACHIEVEMENT_UNLOCKED] Congratulation! You earned achievement: {achievementId}", "ACHIEVEMENTS");
            // Here, trigger notifications or call native systems in the future
        }
    }
}
