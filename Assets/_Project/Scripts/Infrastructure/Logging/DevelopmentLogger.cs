using System;
using UnityEngine;

namespace Tetriblox.Infrastructure.Logging
{
    /// <summary>
    /// Verbose logger for development builds that outputs formatted logs to the Unity Console.
    /// </summary>
    public class DevelopmentLogger : ITetribloxLogger
    {
        /// <summary>Minimum severity actually printed to the Console - Verbose-level noise (every
        /// SFX/haptic trigger, every state Enter/Exit) still gets the full detail written to disk
        /// via FileLogger regardless of this, it just no longer floods the Console during normal
        /// play. Raise/lower for a deeper debugging session if needed.</summary>
        public static LogSeverity MinimumConsoleSeverity = LogSeverity.Info;

        /// <inheritdoc />
        public void Log(LogSeverity severity, string message, string? context = null)
        {
            if (severity < MinimumConsoleSeverity) return;

            string formatted = FormatLog(severity, message, context);
            switch (severity)
            {
                case LogSeverity.Verbose:
                case LogSeverity.Info:
                    Debug.Log(formatted);
                    break;
                case LogSeverity.Warning:
                    Debug.LogWarning(formatted);
                    break;
                case LogSeverity.Error:
                case LogSeverity.Critical:
                    Debug.LogError(formatted);
                    break;
            }
        }

        /// <inheritdoc />
        public void LogException(Exception exception, string message, string? context = null)
        {
            string formatted = FormatLog(LogSeverity.Error, $"{message} - Exception: {exception.Message}", context);
            Debug.LogError(formatted);
            Debug.LogException(exception);
        }

        private string FormatLog(LogSeverity severity, string message, string? context)
        {
            string tag = context != null ? $"[{context}] " : string.Empty;
            return $"[{severity.ToString().ToUpper()}] {tag}{message}";
        }
    }
}
