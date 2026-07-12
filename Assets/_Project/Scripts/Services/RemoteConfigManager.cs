using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Services
{
    /// <summary>
    /// Thin typed facade over IRemoteConfigService's raw key/value store - exposes named
    /// accessors for every value gameplay/economy code actually reads, so call sites don't need
    /// to know exact remote key strings. Fallback values match the values already shipped in
    /// economy.json/GameConfiguration, so a missing or not-yet-fetched key never changes behavior.
    /// </summary>
    public class RemoteConfigManager
    {
        private readonly IRemoteConfigService _remoteConfig;
        private readonly ITetribloxLogger _logger;

        public RemoteConfigManager(IRemoteConfigService remoteConfig, ITetribloxLogger logger)
        {
            _remoteConfig = remoteConfig;
            _logger = logger;
        }

        // Economy multipliers
        public float CoinRewardMultiplier => _remoteConfig.GetFloat("economy_coin_reward_multiplier", 1.0f);
        public float GemRewardMultiplier => _remoteConfig.GetFloat("economy_gem_reward_multiplier", 1.0f);

        // Reward amounts
        public int DailyLoginBaseCoins => _remoteConfig.GetInt("reward_daily_login_base_coins", 50);

        /// <summary>Returns a remote coin-price override for a shop bundle/booster id, or -1 if none is set
        /// (meaning the caller should keep using its local economy.json price).</summary>
        public int GetShopPriceOverride(string itemId) => _remoteConfig.GetInt($"shop_price_override_{itemId}", -1);

        // Challenge rotation
        public bool ChallengeRotationEnabled => _remoteConfig.GetBool("challenge_rotation_enabled", true);

        // Difficulty tuning
        public float GlobalDifficultyMultiplier => _remoteConfig.GetFloat("difficulty_multiplier_global", 1.0f);

        // Ads
        public float RewardedAdCoinBonusMultiplier => _remoteConfig.GetFloat("ads_rewarded_coin_bonus_multiplier", 2.0f);

        // Legal - placeholder URLs until the real documents are published; swapping the remote
        // config value (or the local fallback below) needs no code change.
        public string PrivacyPolicyUrl => _remoteConfig.GetString("legal_privacy_policy_url", "https://PLACEHOLDER-REPLACE-BEFORE-RELEASE.example.com/privacy");
        public string TermsOfServiceUrl => _remoteConfig.GetString("legal_terms_of_service_url", "https://PLACEHOLDER-REPLACE-BEFORE-RELEASE.example.com/terms");

        /// <summary>Re-fetches the backing config (local default just re-reads the local JSON file).</summary>
        public void Refresh()
        {
            _remoteConfig.FetchLatest(success =>
                _logger.Log(LogSeverity.Verbose, $"RemoteConfigManager: refresh completed (success={success})", "REMOTE_CONFIG"));
        }
    }
}
