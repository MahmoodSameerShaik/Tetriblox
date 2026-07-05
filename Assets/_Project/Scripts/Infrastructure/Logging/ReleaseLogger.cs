using System;
using UnityEngine;

namespace Tetriblox.Infrastructure.Logging
{
    /// <summary>
    /// Stripped-down logger for release builds. Ignores Verbose/Info logs to save performance, 
    /// reporting only warnings and errors to Unity Console or crash endpoints.
    /// </summary>
    public class ReleaseLogger : ITetribloxLogger
    {
        /// <inheritdoc />
        public void Log(LogSeverity severity, string message, string? context = null)
        {
            if (severity < LogSeverity.Warning)
            {
                return;
            }

            string formatted = $"[RELEASE_{severity.ToString().ToUpper()}] {(context != null ? $"[{context}] " : "")}{message}";
            if (severity == LogSeverity.Warning)
            {
                Debug.LogWarning(formatted);
            }
            else
            {
                Debug.LogError(formatted);
            }
        }

        /// <inheritdoc />
        public void LogException(Exception exception, string message, string? context = null)
        {
            Debug.LogError($"[RELEASE_ERROR] {(context != null ? $"[{context}] " : "")}{message} - Exception: {exception.Message}");
            Debug.LogException(exception);
        }
    }
}
