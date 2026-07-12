using System;
using System.Collections.Generic;

namespace Tetriblox.Services
{
    [Serializable]
    public class LiveEventDefinition
    {
        public string EventId = string.Empty;
        public string DisplayName = string.Empty;
        public string EventType = string.Empty; // "DoubleCoins"/"DoubleXP"/"WeekendEvent"/"HolidayEvent"
        public string StartTimeIso = string.Empty;
        public string EndTimeIso = string.Empty;
        public float RewardMultiplier = 1f;
    }

    [Serializable]
    internal class LiveEventScheduleSchema
    {
        public List<LiveEventDefinition> Events = new();
    }

    /// <summary>
    /// Governs which live event (if any) is currently active. The default implementation reads a
    /// local pre-scheduled JSON and checks wall-clock time against each event's window - genuinely
    /// functional for events baked into a build ahead of time, not yet remotely toggleable (that
    /// needs combining with IRemoteConfigService in a later phase).
    /// </summary>
    public interface ILiveEventService
    {
        LiveEventDefinition? GetActiveEvent();
        bool IsEventActive(string eventId);

        event Action<LiveEventDefinition>? OnEventStarted;
        event Action<LiveEventDefinition>? OnEventEnded;
    }
}
