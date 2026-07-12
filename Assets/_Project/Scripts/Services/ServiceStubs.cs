using System;
using System.Collections.Generic;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services.Save;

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

        public void PlayButton() => PlaySFX("sfx_ui_button");
        public void PlayDrop() => PlaySFX("sfx_game_drop");
        public void PlayRotate() => PlaySFX("sfx_game_rotate");
        public void PlayHold() => PlaySFX("sfx_game_hold");
        public void PlayClear() => PlaySFX("sfx_game_clear");
        public void PlayCombo() => PlaySFX("sfx_game_combo");
        public void PlayVictory() => PlaySFX("sfx_game_victory");
        public void PlayFailure() => PlaySFX("sfx_game_failure");
        public void PlayMenu() => PlaySFX("sfx_ui_menu");

        // Sprint 4 extensions
        public void PlayPopupOpen() => PlaySFX("sfx_ui_popup_open");
        public void PlayPopupClose() => PlaySFX("sfx_ui_popup_close");
        public void PlayNodeUnlock() => PlaySFX("sfx_map_unlock");
        public void PlayStarEarned() => PlaySFX("sfx_game_star");
        public void PlayLineClear() => PlaySFX("sfx_game_lineclear");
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
        public void VibrateSuccess() { if (_enabled) _logger.Log(LogSeverity.Verbose, "Haptic: Success", "HAPTICS"); }
        public void VibrateFailure() { if (_enabled) _logger.Log(LogSeverity.Verbose, "Haptic: Failure", "HAPTICS"); }
        public void VibrateSelection() { if (_enabled) _logger.Log(LogSeverity.Verbose, "Haptic: Selection", "HAPTICS"); }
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
        private readonly IAnalyticsService _analytics;
        private bool _enabled = true;

        public AdsServiceStub(ITetribloxLogger logger, IAnalyticsService analytics)
        {
            _logger = logger;
            _analytics = analytics;
        }

        public void ShowInterstitial(string placement)
        {
            _logger.Log(LogSeverity.Info, $"Ad: Show Interstitial placement: {placement}", "MONETIZATION");
            _analytics.LogEvent("ad_view", new Dictionary<string, object> { { "placement", placement }, { "type", "Interstitial" } });
        }

        public void ShowRewarded(string placement, Action onComplete)
        {
            _logger.Log(LogSeverity.Info, $"Ad: Show Rewarded placement: {placement}", "MONETIZATION");
            _analytics.LogEvent("ad_view", new Dictionary<string, object> { { "placement", placement }, { "type", "Rewarded" } });
            // Auto complete in developer environment
            onComplete?.Invoke();
        }

        public void SetEnabled(bool enabled) => _enabled = enabled;
    }

    /// <summary>
    /// Development stub for IPurchaseService logging purchases. Auto-approves every purchase (no
    /// real store integration) but still guards against a replayed transaction id being granted
    /// twice, using PlayerSaveData.ProcessedPurchaseIds.
    /// </summary>
    public class PurchaseServiceStub : IPurchaseService
    {
        private readonly ITetribloxLogger _logger;
        private readonly ISaveService _saveService;
        private readonly IAnalyticsService _analytics;

        public PurchaseServiceStub(ITetribloxLogger logger, ISaveService saveService, IAnalyticsService analytics)
        {
            _logger = logger;
            _saveService = saveService;
            _analytics = analytics;
        }

        public void PurchaseProduct(string productId, string transactionId, Action<bool> onComplete)
        {
            if (IsTransactionProcessed(transactionId))
            {
                _logger.Log(LogSeverity.Warning, $"Rejected duplicate purchase replay: transaction '{transactionId}' for product '{productId}' was already processed.", "IAP");
                onComplete?.Invoke(false);
                return;
            }

            _logger.Log(LogSeverity.Info, $"Transaction: Purchase product: {productId} (txn {transactionId})", "IAP");
            _saveService.CurrentSaveData.ProcessedPurchaseIds.Add(transactionId);
            _saveService.Save();
            _analytics.LogEvent("purchase_completed", new Dictionary<string, object> { { "product_id", productId }, { "transaction_id", transactionId } });
            onComplete?.Invoke(true); // Auto approve
        }

        public void RestorePurchases(Action<bool> onComplete)
        {
            _logger.Log(LogSeverity.Info, "Transaction: Restoring purchases", "IAP");
            onComplete?.Invoke(true);
        }

        public bool IsTransactionProcessed(string transactionId) =>
            !string.IsNullOrEmpty(transactionId) && _saveService.CurrentSaveData.ProcessedPurchaseIds.Contains(transactionId);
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
