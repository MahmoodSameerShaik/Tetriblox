using System;

namespace Tetriblox.Services
{
    /// <summary>
    /// Governs mobile video and interstitial ad presentations.
    /// </summary>
    public interface IAdsService
    {
        /// <summary>
        /// Displays a full screen interstitial ad.
        /// </summary>
        void ShowInterstitial(string placement);

        /// <summary>
        /// Displays a rewarded video ad, firing a callback upon completion.
        /// </summary>
        void ShowRewarded(string placement, Action onComplete);

        /// <summary>
        /// Toggles whether player ads are enabled.
        /// </summary>
        void SetEnabled(bool enabled);
    }
}
