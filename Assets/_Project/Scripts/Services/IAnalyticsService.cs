using System.Collections.Generic;

namespace Tetriblox.Services
{
    /// <summary>
    /// Tracks gameplay metrics, user sessions, and performance statistics anonymously.
    /// </summary>
    public interface IAnalyticsService
    {
        /// <summary>
        /// Logs a custom event containing parameterized metrics.
        /// </summary>
        /// <param name="eventName">Descriptive identifier of the event.</param>
        /// <param name="parameters">Data payloads representing metrics.</param>
        void LogEvent(string eventName, Dictionary<string, object>? parameters = null);

        /// <summary>
        /// Toggles whether logging tracking is active.
        /// </summary>
        void SetEnabled(bool enabled);
    }
}
