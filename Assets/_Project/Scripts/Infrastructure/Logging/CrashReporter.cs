using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tetriblox.Infrastructure.Logging
{
    /// <summary>
    /// Observes Application.logMessageReceived (LogType.Exception/Error) and
    /// AppDomain.CurrentDomain.UnhandledException, writing structured crash entries (message,
    /// stack trace, scene, device, build version) to a persistent file. Purely observational -
    /// cannot affect gameplay. Closes a real gap: the existing ITetribloxLogger only captures what
    /// callers explicitly pass to Log()/LogException(); this also catches truly unhandled
    /// exceptions bubbling out of Unity's own callback pump (a coroutine, Update(), a UI callback
    /// nobody wrapped in try/catch).
    /// </summary>
    public static class CrashReporter
    {
        private const string CrashLogFileName = "crash_reports.log";
        private static bool _initialized;
        private static string _logFilePath = string.Empty;

        public static string LogFilePath => _logFilePath;

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            _logFilePath = Path.Combine(Application.persistentDataPath, CrashLogFileName);

            Application.logMessageReceived += OnLogMessageReceived;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        }

        private static void OnLogMessageReceived(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            WriteCrashEntry(message, stackTrace);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            string message = e.ExceptionObject is Exception ex ? ex.Message : (e.ExceptionObject?.ToString() ?? "Unknown unhandled exception");
            string stackTrace = e.ExceptionObject is Exception ex2 ? (ex2.StackTrace ?? string.Empty) : string.Empty;
            WriteCrashEntry(message, stackTrace);
        }

        private static void WriteCrashEntry(string message, string stackTrace)
        {
            try
            {
                string entry =
                    "===== CRASH REPORT =====\n" +
                    $"Time: {DateTime.UtcNow:o}\n" +
                    $"Build Version: {Application.version}\n" +
                    $"Scene: {SceneManager.GetActiveScene().name}\n" +
                    $"Device: {SystemInfo.deviceModel} ({SystemInfo.operatingSystem})\n" +
                    $"Message: {message}\n" +
                    $"Stack Trace:\n{stackTrace}\n\n";

                if (string.IsNullOrEmpty(_logFilePath))
                {
                    _logFilePath = Path.Combine(Application.persistentDataPath, CrashLogFileName);
                }
                File.AppendAllText(_logFilePath, entry);
            }
            catch
            {
                // Never let crash reporting itself crash the app - fail silently.
            }
        }

        /// <summary>Test-only: unsubscribes and clears initialization state so Initialize() can be re-tested.</summary>
        public static void ResetForTests()
        {
            if (_initialized)
            {
                Application.logMessageReceived -= OnLogMessageReceived;
                AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
            }
            _initialized = false;
        }

        /// <summary>Test-only: exercises the same write path a real log-message callback would use.</summary>
        public static void SimulateLogMessageForTests(string message, string stackTrace, LogType type)
        {
            OnLogMessageReceived(message, stackTrace, type);
        }
    }
}
