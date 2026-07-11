using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services.Save;
using Tetriblox.Puzzle.Obstacles;

namespace Tetriblox.Puzzle
{
    [Serializable]
    public class AchievementData
    {
        public string Id = string.Empty;
        public string Title = string.Empty;
        public string Description = string.Empty;
        public string StatName = string.Empty;
        public int TargetValue = 0;
    }

    [Serializable]
    public class AchievementDefinitionsList
    {
        public List<AchievementData> Achievements = new();
    }

    /// <summary>
    /// Tracks achievements by listening to EventBus gameplay milestones.
    /// Mutates stats in player save data without direct engine coupling.
    /// </summary>
    public class AchievementsManager
    {
        private readonly IEventBus _eventBus;
        private readonly ISaveService _saveService;
        private readonly ITetribloxLogger _logger;
        private readonly List<AchievementData> _definitions = new();

        public AchievementsManager(IEventBus eventBus, ISaveService save, ITetribloxLogger logger)
        {
            _eventBus = eventBus;
            _saveService = save;
            _logger = logger;

            LoadDefinitions();

            // Subscribe to various game statistics events
            _eventBus.Subscribe<LineClearedEvent>(OnLinesCleared);
            _eventBus.Subscribe<VictoryEvent>(OnVictory);
            _eventBus.Subscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Subscribe<DestroyObstacleObjectiveEvent>(OnObstacleDestroyed);
            _eventBus.Subscribe<FailureEvent>(OnFailure);
        }

        public void Dispose()
        {
            _eventBus.Unsubscribe<LineClearedEvent>(OnLinesCleared);
            _eventBus.Unsubscribe<VictoryEvent>(OnVictory);
            _eventBus.Unsubscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Unsubscribe<DestroyObstacleObjectiveEvent>(OnObstacleDestroyed);
            _eventBus.Unsubscribe<FailureEvent>(OnFailure);
        }

        private void LoadDefinitions()
        {
            try
            {
                TextAsset asset = Resources.Load<TextAsset>("Achievements/AchievementDefinition");
                if (asset != null)
                {
                    AchievementDefinitionsList list = JsonUtility.FromJson<AchievementDefinitionsList>(asset.text);
                    if (list != null && list.Achievements != null)
                    {
                        _definitions.AddRange(list.Achievements);
                        _logger.Log(LogSeverity.Info, $"Loaded {_definitions.Count} data-driven achievement definitions.", "ACHIEVEMENTS");
                    }
                }
                else
                {
                    _logger.Log(LogSeverity.Warning, "AchievementDefinition.json not found in Resources/Achievements/.", "ACHIEVEMENTS");
                }
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to parse AchievementDefinition JSON asset.", "ACHIEVEMENTS");
            }
        }

        private void OnLinesCleared(LineClearedEvent evt)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            stats.TotalLinesCleared += evt.RowIndices.Count;
            EvaluateAchievements("TotalLinesCleared", stats.TotalLinesCleared);
        }

        private void OnVictory(VictoryEvent evt)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            stats.TotalLevelsWon++;
            EvaluateAchievements("TotalLevelsWon", stats.TotalLevelsWon);
            _saveService.Save();
        }

        private void OnPieceLocked(PieceLockedEvent evt)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            stats.TotalBlocksPlaced++;
            EvaluateAchievements("TotalBlocksPlaced", stats.TotalBlocksPlaced);
        }

        private void OnObstacleDestroyed(DestroyObstacleObjectiveEvent evt)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            stats.TotalObstaclesDestroyed++;
            EvaluateAchievements("TotalObstaclesDestroyed", stats.TotalObstaclesDestroyed);
        }

        private void OnFailure(FailureEvent evt)
        {
            var stats = _saveService.CurrentSaveData.Statistics;
            stats.TotalRetries++;
            EvaluateAchievements("TotalRetries", stats.TotalRetries);
            _saveService.Save();
        }

        private void EvaluateAchievements(string statName, int statValue)
        {
            var saveData = _saveService.CurrentSaveData;
            if (saveData.Achievements == null)
            {
                saveData.Achievements = new List<PlayerAchievementRecord>();
            }

            foreach (var def in _definitions)
            {
                if (def.StatName != statName) continue;

                // Find or create save record
                PlayerAchievementRecord record = saveData.Achievements.Find(r => r.AchievementId == def.Id);
                if (record == null)
                {
                    record = new PlayerAchievementRecord { AchievementId = def.Id };
                    saveData.Achievements.Add(record);
                }

                if (record.Unlocked) continue;

                record.Progress = statValue;
                if (record.Progress >= def.TargetValue)
                {
                    record.Unlocked = true;
                    record.UnlockedTime = DateTime.UtcNow.ToString("o");
                    UnlockAchievement(def);
                }
            }
        }

        private void UnlockAchievement(AchievementData def)
        {
            _logger.Log(LogSeverity.Info, $"[ACHIEVEMENT_UNLOCKED] Congratulations! You earned achievement '{def.Title}': {def.Description}", "ACHIEVEMENTS");
        }
    }
}
