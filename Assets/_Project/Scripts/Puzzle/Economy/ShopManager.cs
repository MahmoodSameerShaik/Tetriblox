using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Services;
using Tetriblox.Services.Save;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Infrastructure.Events;

namespace Tetriblox.Puzzle.Economy
{
    [Serializable]
    public class BoosterPriceConfig
    {
        public string BoosterId = string.Empty;
        public int CoinCost = 100;
        public int GemCost = 0;
    }

    [Serializable]
    public class CoinBundleConfig
    {
        public string BundleId = string.Empty;
        public int CoinsAmount = 1000;
        public int GemCost = 10;
        public string DisplayName = string.Empty;
    }

    [Serializable]
    public class GemBundleConfig
    {
        public string BundleId = string.Empty;
        public int GemsAmount = 100;
        public float PriceUSD = 0.99f;
        public string DisplayName = string.Empty;
    }

    [Serializable]
    public class ShopDataSchema
    {
        public List<BoosterPriceConfig> BoosterPrices = new();
        public List<CoinBundleConfig> CoinBundles = new();
        public List<GemBundleConfig> GemBundles = new();
    }

    /// <summary>
    /// Event fired when a shop purchase is completed.
    /// </summary>
    public class ShopPurchaseCompletedEvent : IEvent
    {
        public string ItemId { get; }
        public string CurrencyUsed { get; }
        public int PricePaid { get; }

        public ShopPurchaseCompletedEvent(string itemId, string currency, int price)
        {
            ItemId = itemId;
            CurrencyUsed = currency;
            PricePaid = price;
        }
    }

    /// <summary>
    /// Validates store purchases, deducts currencies, and processes inventory gains.
    /// </summary>
    public class BoosterShopManager
    {
        private readonly ISaveService _saveService;
        private readonly RewardService _rewardService;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly RemoteConfigManager _remoteConfig;
        private readonly IAnalyticsService _analytics;

        private readonly Dictionary<string, BoosterPriceConfig> _boosterPrices = new();
        private readonly Dictionary<string, CoinBundleConfig> _coinBundles = new();
        private readonly Dictionary<string, GemBundleConfig> _gemBundles = new();

        public BoosterShopManager(
            ISaveService saveService,
            RewardService rewardService,
            IEventBus eventBus,
            ITetribloxLogger logger,
            RemoteConfigManager remoteConfig,
            IAnalyticsService analytics)
        {
            _saveService = saveService;
            _rewardService = rewardService;
            _eventBus = eventBus;
            _logger = logger;
            _remoteConfig = remoteConfig;
            _analytics = analytics;
            LoadConfig();
        }

        /// <summary>Coin cost to actually charge for a booster - a remote config override
        /// (shop_price_override_&lt;boosterId&gt;) takes precedence over the local economy.json price
        /// when present, letting prices be tuned without a build.</summary>
        private int GetEffectiveCoinCost(BoosterPriceConfig config)
        {
            int overridePrice = _remoteConfig.GetShopPriceOverride(config.BoosterId);
            return overridePrice >= 0 ? overridePrice : config.CoinCost;
        }

        private void LoadConfig()
        {
            TextAsset asset = Resources.Load<TextAsset>("Economy/economy");
            if (asset != null)
            {
                try
                {
                    var data = JsonUtility.FromJson<ShopDataSchema>(asset.text);
                    if (data?.BoosterPrices != null)
                    {
                        foreach (var bp in data.BoosterPrices) _boosterPrices[bp.BoosterId] = bp;
                    }
                    if (data?.CoinBundles != null)
                    {
                        foreach (var cb in data.CoinBundles) _coinBundles[cb.BundleId] = cb;
                    }
                    if (data?.GemBundles != null)
                    {
                        foreach (var gb in data.GemBundles) _gemBundles[gb.BundleId] = gb;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogException(ex, "Failed to load Shop config from economy.json", "SHOP_MANAGER");
                }
            }

            // Fallback default booster prices
            EnsureBoosterFallback("Undo", 100);
            EnsureBoosterFallback("Hammer", 200);
            EnsureBoosterFallback("Bomb", 300);
            EnsureBoosterFallback("Shuffle", 150);
            EnsureBoosterFallback("Freeze", 250);
            EnsureBoosterFallback("Hint", 120);
        }

        private void EnsureBoosterFallback(string bId, int coins)
        {
            if (!_boosterPrices.ContainsKey(bId))
            {
                _boosterPrices[bId] = new BoosterPriceConfig { BoosterId = bId, CoinCost = coins };
            }
        }

        public IReadOnlyCollection<BoosterPriceConfig> GetBoosterPrices() => _boosterPrices.Values;

        /// <summary>Public display-price lookup - matches exactly what BuyBooster will charge,
        /// including any active remote config price override, so the shop UI never shows a
        /// different price than what gets deducted.</summary>
        public int GetDisplayCoinCost(string boosterId) =>
            _boosterPrices.TryGetValue(boosterId, out var config) ? GetEffectiveCoinCost(config) : 0;
        public IReadOnlyCollection<CoinBundleConfig> GetCoinBundles() => _coinBundles.Values;
        public IReadOnlyCollection<GemBundleConfig> GetGemBundles() => _gemBundles.Values;

        public bool BuyBooster(string boosterId)
        {
            if (!_boosterPrices.TryGetValue(boosterId, out var config)) return false;

            int coinCost = GetEffectiveCoinCost(config);
            var saveData = _saveService.CurrentSaveData;
            if (saveData.Inventory.Coins >= coinCost)
            {
                // Deduct coins
                saveData.Inventory.Coins -= coinCost;
                saveData.Inventory.CoinsSpent += coinCost;
                saveData.Inventory.BoostersPurchased++;

                // Track analytics on booster save slot
                var bState = saveData.Inventory.Boosters.Find(b => b.BoosterId == boosterId);
                if (bState != null)
                {
                    bState.Purchased++;
                    bState.CoinsSpent += coinCost;
                }

                _saveService.Save();

                // Grant booster
                _rewardService.GrantReward(RewardType.Booster, boosterId, 1, "ShopPurchase");

                _eventBus.Publish(new ShopPurchaseCompletedEvent(boosterId, "Coins", coinCost));
                _analytics.LogEvent("shop_purchase", new Dictionary<string, object> { { "item_id", boosterId }, { "currency", "Coins" }, { "price", coinCost } });
                return true;
            }

            _logger.Log(LogSeverity.Warning, $"Insufficient coins to buy booster {boosterId}.", "SHOP_MANAGER");
            return false;
        }

        public bool BuyCoinsPack(string bundleId)
        {
            if (!_coinBundles.TryGetValue(bundleId, out var config)) return false;

            var saveData = _saveService.CurrentSaveData;
            if (saveData.Inventory.Gems >= config.GemCost)
            {
                // Deduct gems
                saveData.Inventory.Gems -= config.GemCost;
                saveData.Inventory.GemsSpent += config.GemCost;
                _saveService.Save();

                // Grant coins
                _rewardService.GrantReward(RewardType.Coins, "", config.CoinsAmount, "CoinsShopBundle");

                _eventBus.Publish(new ShopPurchaseCompletedEvent(bundleId, "Diamonds", config.GemCost));
                _analytics.LogEvent("shop_purchase", new Dictionary<string, object> { { "item_id", bundleId }, { "currency", "Diamonds" }, { "price", config.GemCost } });
                return true;
            }

            _logger.Log(LogSeverity.Warning, $"Insufficient gems to buy coins bundle {bundleId}.", "SHOP_MANAGER");
            return false;
        }

        public bool BuyGemsPack(string bundleId)
        {
            if (!_gemBundles.TryGetValue(bundleId, out var config)) return false;

            // Grant gems (Mock USD packs)
            _rewardService.GrantReward(RewardType.Gems, "", config.GemsAmount, "GemsShopBundle");

            _eventBus.Publish(new ShopPurchaseCompletedEvent(bundleId, "USD", 0));
            _analytics.LogEvent("shop_purchase", new Dictionary<string, object> { { "item_id", bundleId }, { "currency", "USD" }, { "price", config.PriceUSD } });
            return true;
        }
    }
}
