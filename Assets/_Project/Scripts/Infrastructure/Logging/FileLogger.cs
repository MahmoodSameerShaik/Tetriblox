using System;
using System.IO;
using UnityEngine;

namespace Tetriblox.Infrastructure.Logging
{
    /// <summary>
    /// Writes log messages and exceptions directly to a log file in persistent storage.
    /// Useful for post-mortem debugging of QA and Release builds.
    /// </summary>
    public class FileLogger : ITetribloxLogger
    {
        private readonly string _filePath;
        private readonly ITetribloxLogger _fallbackLogger;

        /// <summary>
        /// Initializes a new instance of the <see cref="FileLogger"/> class.
        /// </summary>
        /// <param name="fileName">The filename to write logs to.</param>
        /// <param name="fallbackLogger">Fallback logger for immediate console output.</param>
        public FileLogger(string fileName, ITetribloxLogger fallbackLogger)
        {
            _filePath = Path.Combine(Application.persistentDataPath, fileName);
            _fallbackLogger = fallbackLogger;
            InitializeLogFile();
        }

        private void InitializeLogFile()
        {
            try
            {
                // Clear log file on startup to prevent unbounded growth
                File.WriteAllText(_filePath, $"--- Tetriblox Session Log Started: {DateTime.Now} ---\n");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FILE_LOGGER] Failed to initialize log file at {_filePath}: {ex.Message}");
            }
        }

        /// <inheritdoc />
        public void Log(LogSeverity severity, string message, string? context = null)
        {
            _fallbackLogger.Log(severity, message, context);

            try
            {
                string tag = context != null ? $"[{context}] " : string.Empty;
                string line = $"[{DateTime.Now:HH:mm:ss.fff}] [{severity.ToString().ToUpper()}] {tag}{message}{Environment.NewLine}";
                File.AppendAllText(_filePath, line);
            }
            catch
            {
                // Fail silently to prevent recursive crash during log failure
            }
        }

        /// <inheritdoc />
        public void LogException(Exception exception, string message, string? context = null)
        {
            _fallbackLogger.LogException(exception, message, context);

            try
            {
                string tag = context != null ? $"[{context}] " : string.Empty;
                string line = $"[{DateTime.Now:HH:mm:ss.fff}] [EXCEPTION] {tag}{message}{Environment.NewLine}Exception: {exception}{Environment.NewLine}";
                File.AppendAllText(_filePath, line);
            }
            catch
            {
                // Fail silently
            }
        }
    }
}
