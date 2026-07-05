using System;
using UnityEngine;

namespace Tetriblox.Infrastructure.Logging
{
    /// <summary>
    /// Verbose logger for development builds that outputs formatted logs to the Unity Console.
    /// </summary>
    public class DevelopmentLogger : ITetribloxLogger
    {
        /// <inheritdoc />
        public void Log(LogSeverity severity, string message, string? context = null)
        {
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
