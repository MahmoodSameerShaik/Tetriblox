using System;

namespace Tetriblox.Infrastructure.Logging
{
    /// <summary>
    /// Log severity levels.
    /// </summary>
    public enum LogSeverity
    {
        Verbose,
        Info,
        Warning,
        Error,
        Critical
    }

    /// <summary>
    /// Core logging abstraction to centralize messaging and error reporting.
    /// </summary>
    public interface ITetribloxLogger
    {
        /// <summary>
        /// Logs a message at the specified severity.
        /// </summary>
        /// <param name="severity">The log severity level.</param>
        /// <param name="message">The text message to log.</param>
        /// <param name="context">Optional sender or system context.</param>
        void Log(LogSeverity severity, string message, string? context = null);

        /// <summary>
        /// Logs an exception with descriptive details.
        /// </summary>
        /// <param name="exception">The encountered exception.</param>
        /// <param name="message">Contextual message explaining what failed.</param>
        /// <param name="context">Optional system context.</param>
        void LogException(Exception exception, string message, string? context = null);
    }
}
