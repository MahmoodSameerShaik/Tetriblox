using System;
using System.Collections.Generic;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Services
{
    /// <summary>
    /// Development stub for IAudioService logging activities to ITetribloxLogger.
    /// </summary>
    public class AudioServiceStub : IAudioService
    {
        private readonly ITetribloxLogger _logger;

        public AudioServiceStub(ITetribloxLogger logger) => _logger = logger;

        public void PlaySFX(string clipKey) => _logger.Log(LogSeverity.Verbose, $"Play SFX: {clipKey}", "AUDIO");
        public void PlayMusic(string trackKey, bool loop = true) => _logger.Log(LogSeverity.Verbose, $"Play Music: {trackKey} (loop={loop})", "AUDIO");
        public void StopMusic() => _logger.Log(LogSeverity.Verbose, "Stop Music", "AUDIO");
        public void SetSFXVolume(float volume) => _logger.Log(LogSeverity.Verbose, $"Set SFX Volume: {volume}", "AUDIO");
        public void SetMusicVolume(float volume) => _logger.Log(LogSeverity.Verbose, $"Set Music Volume: {volume}", "AUDIO");
    }

    /// <summary>
    /// Development stub for IHapticsService logging triggers.
    /// </summary>
    public class HapticsServiceStub : IHapticsService
    {
        private readonly ITetribloxLogger _logger;
        private bool _enabled = true;

        public HapticsServiceStub(ITetribloxLogger logger) => _logger = logger;

        public void VibrateLight() { if (_enabled) _logger.Log(LogSeverity.Verbose, "Haptic: Light Vibration", "HAPTICS"); }
        public void VibrateMedium() { if (_enabled) _logger.Log(LogSeverity.Verbose, "Haptic: Medium Vibration", "HAPTICS"); }
        public void VibrateHeavy() { if (_enabled) _logger.Log(LogSeverity.Verbose, "Haptic: Heavy Vibration", "HAPTICS"); }
        public void SetEnabled(bool enabled) => _enabled = enabled;
    }

    /// <summary>
    /// Development stub for IAnalyticsService printing events.
    /// </summary>
    public class AnalyticsServiceStub : IAnalyticsService
    {
        private readonly ITetribloxLogger _logger;
        private bool _enabled = true;

        public AnalyticsServiceStub(ITetribloxLogger logger) => _logger = logger;

        public void LogEvent(string eventName, Dictionary<string, object>? parameters = null)
        {
            if (!_enabled) return;
            string paramText = "";
            if (parameters != null)
            {
                foreach (var pair in parameters) paramText += $"{pair.Key}={pair.Value}, ";
            }
            _logger.Log(LogSeverity.Info, $"Telemetry Event: {eventName} - Params: {paramText}", "ANALYTICS");
        }

        public void SetEnabled(bool enabled) => _enabled = enabled;
    }

    /// <summary>
    /// Development stub for INotificationService logging scheduling.
    /// </summary>
    public class NotificationServiceStub : INotificationService
    {
        private readonly ITetribloxLogger _logger;
        private bool _enabled = true;

        public NotificationServiceStub(ITetribloxLogger logger) => _logger = logger;

        public void ScheduleNotification(string id, string title, string body, DateTime triggerTime)
        {
            if (_enabled) _logger.Log(LogSeverity.Verbose, $"Schedule Notification [{id}]: '{title}' at {triggerTime}", "NOTIFICATION");
        }

        public void CancelNotification(string id)
        {
            if (_enabled) _logger.Log(LogSeverity.Verbose, $"Cancel Notification [{id}]", "NOTIFICATION");
        }

        public void SetEnabled(bool enabled) => _enabled = enabled;
    }

    /// <summary>
    /// Development stub for IAdsService logging interstitial/reward presentations.
    /// </summary>
    public class AdsServiceStub : IAdsService
    {
        private readonly ITetribloxLogger _logger;
        private bool _enabled = true;

        public AdsServiceStub(ITetribloxLogger logger) => _logger = logger;

        public void ShowInterstitial(string placement) => _logger.Log(LogSeverity.Info, $"Ad: Show Interstitial placement: {placement}", "MONETIZATION");

        public void ShowRewarded(string placement, Action onComplete)
        {
            _logger.Log(LogSeverity.Info, $"Ad: Show Rewarded placement: {placement}", "MONETIZATION");
            // Auto complete in developer environment
            onComplete?.Invoke();
        }

        public void SetEnabled(bool enabled) => _enabled = enabled;
    }

    /// <summary>
    /// Development stub for IPurchaseService logging purchases.
    /// </summary>
    public class PurchaseServiceStub : IPurchaseService
    {
        private readonly ITetribloxLogger _logger;

        public PurchaseServiceStub(ITetribloxLogger logger) => _logger = logger;

        public void PurchaseProduct(string productId, Action<bool> onComplete)
        {
            _logger.Log(LogSeverity.Info, $"Transaction: Purchase product: {productId}", "IAP");
            onComplete?.Invoke(true); // Auto approve
        }

        public void RestorePurchases(Action<bool> onComplete)
        {
            _logger.Log(LogSeverity.Info, "Transaction: Restoring purchases", "IAP");
            onComplete?.Invoke(true);
        }
    }

    /// <summary>
    /// Development stub for ILocalizationService.
    /// </summary>
    public class LocalizationServiceStub : ILocalizationService
    {
        private readonly ITetribloxLogger _logger;
        public string CurrentLanguage { get; private set; } = "en";

        public LocalizationServiceStub(ITetribloxLogger logger) => _logger = logger;

        public string GetString(string key)
        {
            // Identity dictionary for stubs
            return $"[{CurrentLanguage}] {key}";
        }

        public void SetLanguage(string languageCode)
        {
            CurrentLanguage = languageCode;
            _logger.Log(LogSeverity.Verbose, $"Language changed to {languageCode}", "LOCALIZATION");
        }
    }
}
