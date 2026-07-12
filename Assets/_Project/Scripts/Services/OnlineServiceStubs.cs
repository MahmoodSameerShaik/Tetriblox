using System;
using System.Collections.Generic;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services.Save;
using UnityEngine;

namespace Tetriblox.Services
{
    /// <summary>
    /// Debug/admin toggle (Sprint 13 Part 12 "Simulate Offline Mode") that online service
    /// implementations can check before attempting a real network operation. The local defaults
    /// have no real network call to skip, but LocalCloudSaveService still honors it so the admin
    /// tool has an observable effect and a real backend later has a ready hook to check.
    /// </summary>
    public static class NetworkSimulationState
    {
        public static bool ForceOffline;
    }

    /// <summary>
    /// Local/offline default for ICloudSaveService. Wraps the existing local-file ISaveService -
    /// there is no backend to sync with yet, so SyncUp/SyncDown just persist/reload locally and
    /// stamp PlayerAccount.LastSyncTime, matching "gameplay must continue functioning without
    /// internet" by construction (there is no network call to fail).
    /// </summary>
    public class LocalCloudSaveService : ICloudSaveService
    {
        private readonly ISaveService _saveService;
        private readonly ITetribloxLogger _logger;

        public bool IsSyncing { get; private set; }
        public DateTime? LastSyncTime { get; private set; }
        public event Action<SyncConflict>? OnConflictDetected;

        public LocalCloudSaveService(ISaveService saveService, ITetribloxLogger logger)
        {
            _saveService = saveService;
            _logger = logger;
        }

        public void SyncUp(Action<bool> onComplete)
        {
            if (NetworkSimulationState.ForceOffline)
            {
                _logger.Log(LogSeverity.Warning, "Cloud sync (local default): SyncUp skipped - offline mode simulated.", "CLOUD_SAVE");
                onComplete?.Invoke(false);
                return;
            }

            IsSyncing = true;
            _saveService.Save();
            StampSyncTime();
            IsSyncing = false;
            _logger.Log(LogSeverity.Verbose, "Cloud sync (local default): SyncUp completed.", "CLOUD_SAVE");
            onComplete?.Invoke(true);
        }

        public void SyncDown(Action<bool> onComplete)
        {
            if (NetworkSimulationState.ForceOffline)
            {
                _logger.Log(LogSeverity.Warning, "Cloud sync (local default): SyncDown skipped - offline mode simulated.", "CLOUD_SAVE");
                onComplete?.Invoke(false);
                return;
            }

            IsSyncing = true;
            _saveService.Load();
            StampSyncTime();
            IsSyncing = false;
            _logger.Log(LogSeverity.Verbose, "Cloud sync (local default): SyncDown completed.", "CLOUD_SAVE");
            onComplete?.Invoke(true);
        }

        // Kept for parity with a real backend's future conflict reporting - never invoked locally.
        internal void RaiseConflict(SyncConflict conflict) => OnConflictDetected?.Invoke(conflict);

        private void StampSyncTime()
        {
            LastSyncTime = DateTime.UtcNow;
            _saveService.CurrentSaveData.Account.LastSyncTime = LastSyncTime.Value.ToString("o");
        }
    }

    /// <summary>
    /// Local/offline default for IAuthenticationService. Anonymous sign-in generates and persists
    /// a stable local GUID as PlayerId; platform sign-in methods honestly report failure since no
    /// SDK is integrated, rather than faking success.
    /// </summary>
    public class LocalAuthenticationService : IAuthenticationService
    {
        private readonly ISaveService _saveService;
        private readonly ITetribloxLogger _logger;

        public LocalAuthenticationService(ISaveService saveService, ITetribloxLogger logger)
        {
            _saveService = saveService;
            _logger = logger;
        }

        public string? PlayerId => _saveService.CurrentSaveData.Account.PlayerId;
        public bool IsAuthenticated => !string.IsNullOrEmpty(PlayerId);

        public void SignInAnonymously(Action<bool> onComplete)
        {
            PlayerAccount account = _saveService.CurrentSaveData.Account;
            if (string.IsNullOrEmpty(account.PlayerId))
            {
                account.PlayerId = Guid.NewGuid().ToString("N");
                account.IsAnonymous = true;
                if (string.IsNullOrEmpty(account.DeviceId))
                {
                    account.DeviceId = SystemInfo.deviceUniqueIdentifier;
                }
                _saveService.Save();
                _logger.Log(LogSeverity.Info, $"Anonymous sign-in: generated PlayerId {account.PlayerId}", "AUTH");
            }
            else
            {
                _logger.Log(LogSeverity.Verbose, $"Anonymous sign-in: already signed in as {account.PlayerId}", "AUTH");
            }
            onComplete?.Invoke(true);
        }

        public void SignInWithGooglePlayGames(Action<bool> onComplete)
        {
            _logger.Log(LogSeverity.Warning, "Google Play Games sign-in unavailable - no SDK integrated.", "AUTH");
            onComplete?.Invoke(false);
        }

        public void SignInWithGameCenter(Action<bool> onComplete)
        {
            _logger.Log(LogSeverity.Warning, "Game Center sign-in unavailable - no SDK integrated.", "AUTH");
            onComplete?.Invoke(false);
        }
    }

    /// <summary>
    /// Local/offline default for ILeaderboardService. Stores only the local player's own personal
    /// best per leaderboard id - honest single-player behavior, ready for a real backend to
    /// provide actual global rankings later without changing the interface.
    /// </summary>
    public class LocalLeaderboardService : ILeaderboardService
    {
        private readonly ISaveService _saveService;
        private readonly ITetribloxLogger _logger;
        private readonly IAnalyticsService _analytics;

        public LocalLeaderboardService(ISaveService saveService, ITetribloxLogger logger, IAnalyticsService analytics)
        {
            _saveService = saveService;
            _logger = logger;
            _analytics = analytics;
        }

        public void SubmitScore(string leaderboardId, int score, Action<bool> onComplete)
        {
            List<LeaderboardPersonalBest> bests = _saveService.CurrentSaveData.LeaderboardBests;
            LeaderboardPersonalBest? entry = bests.Find(b => b.LeaderboardId == leaderboardId);
            if (entry == null)
            {
                entry = new LeaderboardPersonalBest { LeaderboardId = leaderboardId };
                bests.Add(entry);
            }

            _analytics.LogEvent("leaderboard_entry", new Dictionary<string, object> { { "leaderboard_id", leaderboardId }, { "score", score } });

            if (score > entry.BestScore)
            {
                entry.BestScore = score;
                entry.AchievedAtIso = DateTime.UtcNow.ToString("o");
                _saveService.Save();
                _logger.Log(LogSeverity.Info, $"New personal best for '{leaderboardId}': {score}", "LEADERBOARD");
            }
            onComplete?.Invoke(true);
        }

        public void GetTopScores(string leaderboardId, int count, Action<List<LeaderboardEntry>> onComplete)
        {
            var result = new List<LeaderboardEntry>();
            LeaderboardPersonalBest? entry = _saveService.CurrentSaveData.LeaderboardBests.Find(b => b.LeaderboardId == leaderboardId);
            if (entry != null)
            {
                PlayerAccount account = _saveService.CurrentSaveData.Account;
                result.Add(new LeaderboardEntry
                {
                    PlayerId = account.PlayerId,
                    DisplayName = string.IsNullOrEmpty(account.DisplayName) ? "You" : account.DisplayName,
                    Score = entry.BestScore,
                    SubmittedAtIso = entry.AchievedAtIso
                });
            }
            onComplete?.Invoke(result);
        }

        public void GetPlayerRank(string leaderboardId, Action<int?> onComplete)
        {
            LeaderboardPersonalBest? entry = _saveService.CurrentSaveData.LeaderboardBests.Find(b => b.LeaderboardId == leaderboardId);
            onComplete?.Invoke(entry != null ? 1 : (int?)null);
        }
    }

    [Serializable]
    internal class RemoteConfigEntry
    {
        public string Key = string.Empty;
        public string Value = string.Empty;
    }

    [Serializable]
    internal class RemoteConfigSchema
    {
        public List<RemoteConfigEntry> Values = new();
    }

    /// <summary>
    /// Local/offline default for IRemoteConfigService. Reads Resources/RemoteConfig/remote_config.json
    /// using the same Resources.Load pattern GameConfiguration already uses - a real remote config
    /// backend later only needs to override FetchLatest to populate the same key-value store.
    /// </summary>
    public class LocalRemoteConfigService : IRemoteConfigService
    {
        private readonly ITetribloxLogger _logger;
        private readonly Dictionary<string, string> _values = new();

        public LocalRemoteConfigService(ITetribloxLogger logger)
        {
            _logger = logger;
            FetchLatest(_ => { });
        }

        public void FetchLatest(Action<bool> onComplete)
        {
            _values.Clear();
            TextAsset asset = Resources.Load<TextAsset>("RemoteConfig/remote_config");
            if (asset != null)
            {
                try
                {
                    RemoteConfigSchema schema = JsonUtility.FromJson<RemoteConfigSchema>(asset.text);
                    if (schema?.Values != null)
                    {
                        foreach (RemoteConfigEntry entry in schema.Values)
                        {
                            _values[entry.Key] = entry.Value;
                        }
                    }
                    _logger.Log(LogSeverity.Info, $"Remote config (local default) loaded {_values.Count} keys.", "REMOTE_CONFIG");
                    onComplete?.Invoke(true);
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogException(ex, "Failed to parse remote_config.json", "REMOTE_CONFIG");
                }
            }
            else
            {
                _logger.Log(LogSeverity.Warning, "RemoteConfig/remote_config.json not found in Resources - using fallback values only.", "REMOTE_CONFIG");
            }
            onComplete?.Invoke(false);
        }

        public int GetInt(string key, int fallback) => _values.TryGetValue(key, out string v) && int.TryParse(v, out int r) ? r : fallback;
        public float GetFloat(string key, float fallback) => _values.TryGetValue(key, out string v) && float.TryParse(v, out float r) ? r : fallback;
        public string GetString(string key, string fallback) => _values.TryGetValue(key, out string v) ? v : fallback;
        public bool GetBool(string key, bool fallback) => _values.TryGetValue(key, out string v) && bool.TryParse(v, out bool r) ? r : fallback;
    }

    /// <summary>
    /// Local/offline default for ILiveEventService. Reads a pre-scheduled Resources/Events/live_events.json
    /// and compares wall-clock UTC time against each event's window - genuinely functional for
    /// events baked into a build ahead of time, not yet remotely toggleable.
    /// </summary>
    public class LocalLiveEventService : ILiveEventService
    {
        private readonly ITetribloxLogger _logger;
        private readonly List<LiveEventDefinition> _events = new();
        private string? _lastActiveEventId;

        public event Action<LiveEventDefinition>? OnEventStarted;
        public event Action<LiveEventDefinition>? OnEventEnded;

        public LocalLiveEventService(ITetribloxLogger logger)
        {
            _logger = logger;
            LoadSchedule();
            _lastActiveEventId = GetActiveEvent()?.EventId;
        }

        private void LoadSchedule()
        {
            TextAsset asset = Resources.Load<TextAsset>("Events/live_events");
            if (asset == null)
            {
                _logger.Log(LogSeverity.Verbose, "Events/live_events.json not found in Resources - no live events scheduled.", "LIVE_EVENTS");
                return;
            }

            try
            {
                LiveEventScheduleSchema schema = JsonUtility.FromJson<LiveEventScheduleSchema>(asset.text);
                if (schema?.Events != null)
                {
                    _events.AddRange(schema.Events);
                }
                _logger.Log(LogSeverity.Info, $"Live events (local default) loaded {_events.Count} scheduled events.", "LIVE_EVENTS");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to parse live_events.json", "LIVE_EVENTS");
            }
        }

        private string? _forcedEventIdOverride;

        public LiveEventDefinition? GetActiveEvent()
        {
            if (_forcedEventIdOverride != null)
            {
                return _events.Find(e => e.EventId == _forcedEventIdOverride);
            }

            DateTime now = DateTime.UtcNow;
            foreach (LiveEventDefinition evt in _events)
            {
                if (DateTime.TryParse(evt.StartTimeIso, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime start) &&
                    DateTime.TryParse(evt.EndTimeIso, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime end) &&
                    now >= start && now < end)
                {
                    return evt;
                }
            }
            return null;
        }

        public bool IsEventActive(string eventId) => GetActiveEvent()?.EventId == eventId;

        /// <summary>Full read-only schedule, for admin/debug tooling that needs to list events to switch to.</summary>
        public IReadOnlyList<LiveEventDefinition> GetAllScheduledEvents() => _events;

        /// <summary>Admin/debug-only override: forces GetActiveEvent to report the given event id
        /// regardless of its scheduled window, or clears the override when eventId is null. Not part
        /// of ILiveEventService since production/gameplay code should never call this.</summary>
        public void ForceActivateForTesting(string? eventId) => _forcedEventIdOverride = eventId;

        /// <summary>Re-checks the active event and fires start/end events on a transition. Call periodically
        /// (e.g. on scene entry) since this service has no MonoBehaviour ticker of its own.</summary>
        public void RefreshActiveEvent()
        {
            LiveEventDefinition? active = GetActiveEvent();
            string? activeId = active?.EventId;
            if (activeId == _lastActiveEventId) return;

            if (active != null)
            {
                OnEventStarted?.Invoke(active);
            }
            else if (_lastActiveEventId != null)
            {
                LiveEventDefinition? ended = _events.Find(e => e.EventId == _lastActiveEventId);
                if (ended != null) OnEventEnded?.Invoke(ended);
            }
            _lastActiveEventId = activeId;
        }
    }
}
