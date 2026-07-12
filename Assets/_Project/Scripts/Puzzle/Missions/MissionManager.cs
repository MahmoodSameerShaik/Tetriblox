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
    public class MissionDefinition
    {
        public string MissionId = string.Empty;
        public string Description = string.Empty;
        public string MissionType = string.Empty; // ClearLines, PlayLevels, UseBooster, PerfectWin
        public int TargetValue = 10;
        public int RewardCoins = 100;
        public int RewardXp = 20;
    }

    [Serializable]
    public class MissionCatalogSchema
    {
        public List<MissionDefinition> Missions = new();
    }

    /// <summary>
    /// Event fired when a mission is completed.
    /// </summary>
    public class MissionCompletedEvent : IEvent
    {
        public PlayerMissionRecord Record { get; }
        public MissionDefinition Definition { get; }

        public MissionCompletedEvent(PlayerMissionRecord record, MissionDefinition def)
        {
            Record = record;
            Definition = def;
        }
    }

    /// <summary>
    /// Event fired when active missions are refreshed.
    /// </summary>
    public class MissionsRefreshedEvent : IEvent
    {
    }

    /// <summary>
    /// Governs daily mission generation from catalog templates, updates live metrics, and handles reward collection.
    /// </summary>
    public class MissionManager
    {
        private readonly ISaveService _saveService;
        private readonly RewardService _rewardService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly List<MissionDefinition> _catalog = new();

        public MissionManager(
            ISaveService saveService,
            RewardService rewardService,
            IEventBus eventBus,
            ITetribloxLogger logger)
        {
            _saveService = saveService;
            _rewardService = rewardService;
            _eventBus = eventBus;
            _logger = logger;
            LoadCatalog();
            RefreshActiveMissionsIfNeeded();

            // Subscribe to victory event to record statistics increments
            _eventBus.Subscribe<VictoryEvent>(OnVictory);
        }

        private void LoadCatalog()
        {
            TextAsset asset = Resources.Load<TextAsset>("Missions/missions");
            if (asset != null)
            {
                try
                {
                    var data = JsonUtility.FromJson<MissionCatalogSchema>(asset.text);
                    if (data?.Missions != null)
                    {
                        _catalog.AddRange(data.Missions);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogException(ex, "Failed to load missions catalog from missions.json", "MISSION_MANAGER");
                }
            }

            // Fallbacks if empty
            if (_catalog.Count == 0)
            {
                _catalog.Add(new MissionDefinition { MissionId = "mission_lines_20", Description = "Clear 20 lines total", MissionType = "ClearLines", TargetValue = 20 });
                _catalog.Add(new MissionDefinition { MissionId = "mission_levels_3", Description = "Complete 3 levels successfully", MissionType = "PlayLevels", TargetValue = 3 });
                _catalog.Add(new MissionDefinition { MissionId = "mission_hammer_2", Description = "Use Hammer booster 2 times", MissionType = "UseBooster", TargetValue = 2 });
            }
        }

        public IReadOnlyList<MissionDefinition> GetCatalog() => _catalog;

        public MissionDefinition? GetDefinition(string missionId)
        {
            return _catalog.Find(m => m.MissionId == missionId);
        }

        public void RefreshActiveMissionsIfNeeded(bool force = false)
        {
            var saveData = _saveService.CurrentSaveData;
            string lastRefreshStr = saveData.Inventory.LastMissionRefreshDate;

            bool needsRefresh = force || saveData.Inventory.ActiveMissions.Count == 0;

            if (!needsRefresh && DateTime.TryParse(lastRefreshStr, out var lastRefresh))
            {
                var lastLocal = lastRefresh.ToLocalTime();
                var nowLocal = DateTime.UtcNow.ToLocalTime();
                needsRefresh = nowLocal.Date > lastLocal.Date;
            }

            if (needsRefresh)
            {
                saveData.Inventory.ActiveMissions.Clear();

                // Select 3 random missions from catalog
                var temp = new List<MissionDefinition>(_catalog);
                int count = Mathf.Min(3, temp.Count);

                for (int i = 0; i < count; i++)
                {
                    int idx = UnityEngine.Random.Range(0, temp.Count);
                    var selected = temp[idx];
                    temp.RemoveAt(idx);

                    saveData.Inventory.ActiveMissions.Add(new PlayerMissionRecord
                    {
                        MissionId = selected.MissionId,
                        CurrentProgress = 0,
                        Completed = false,
                        RewardClaimed = false
                    });
                }

                saveData.Inventory.LastMissionRefreshDate = DateTime.UtcNow.ToString("o");
                _saveService.Save();

                _logger.Log(LogSeverity.Info, "Refreshed daily missions catalog.", "MISSION_MANAGER");
                _eventBus.Publish(new MissionsRefreshedEvent());
            }
        }

        private void OnVictory(VictoryEvent evt)
        {
            // Record level completion
            UpdateMissionProgress("PlayLevels", 1);
            
            // Check perfect completion (no booster was active/used during this level attempt)
            // For now, let's increment if game finished with positive conditions
            UpdateMissionProgress("PerfectWin", 1);
        }

        public void UpdateMissionProgress(string missionType, int delta)
        {
            var saveData = _saveService.CurrentSaveData;
            bool changed = false;

            foreach (var rec in saveData.Inventory.ActiveMissions)
            {
                if (rec.Completed) continue;

                var def = GetDefinition(rec.MissionId);
                if (def != null && def.MissionType.Equals(missionType, StringComparison.OrdinalIgnoreCase))
                {
                    rec.CurrentProgress = Mathf.Min(rec.CurrentProgress + delta, def.TargetValue);
                    changed = true;

                    if (rec.CurrentProgress >= def.TargetValue)
                    {
                        rec.Completed = true;
                        _logger.Log(LogSeverity.Info, $"Mission Completed: {def.Description}", "MISSION_MANAGER");
                        _eventBus.Publish(new MissionCompletedEvent(rec, def));
                    }
                }
            }

            if (changed)
            {
                _saveService.Save();
            }
        }

        public bool ClaimMissionReward(string missionId)
        {
            var saveData = _saveService.CurrentSaveData;
            var rec = saveData.Inventory.ActiveMissions.Find(m => m.MissionId == missionId);
            if (rec == null || !rec.Completed || rec.RewardClaimed)
            {
                return false;
            }

            var def = GetDefinition(missionId);
            if (def == null) return false;

            rec.RewardClaimed = true;

            _saveService.BeginBatch();
            _saveService.Save();

            // Disburse rewards
            _rewardService.GrantReward(RewardType.Coins, "", def.RewardCoins, $"Mission_{missionId}");
            _rewardService.GrantReward(RewardType.XP, "", def.RewardXp, $"Mission_{missionId}");
            _saveService.EndBatch();

            return true;
        }
    }
}
