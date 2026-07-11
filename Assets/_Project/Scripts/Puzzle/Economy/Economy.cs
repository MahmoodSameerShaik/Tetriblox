using System;
using Tetriblox.Infrastructure;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services.Save;

namespace Tetriblox.Puzzle.Economy
{
    /// <summary>
    /// Governs coin balance updates and transaction validations.
    /// </summary>
    public class CoinManager
    {
        private readonly ISaveService _saveService;
        private readonly ITetribloxLogger _logger;

        public event Action<int>? OnCoinsChanged;

        public CoinManager(ISaveService save, ITetribloxLogger logger)
        {
            _saveService = save;
            _logger = logger;
        }

        public int Coins => _saveService.CurrentSaveData.Inventory.Coins;

        public void AddCoins(int amount)
        {
            _saveService.CurrentSaveData.Inventory.Coins += amount;
            _logger.Log(LogSeverity.Verbose, $"Granted {amount} coins. New Balance: {Coins}", "ECONOMY");
            OnCoinsChanged?.Invoke(Coins);
        }

        public bool TrySpendCoins(int amount)
        {
            if (Coins < amount)
            {
                _logger.Log(LogSeverity.Verbose, $"Insufficient coins to spend {amount}.", "ECONOMY");
                return false;
            }
            _saveService.CurrentSaveData.Inventory.Coins -= amount;
            _logger.Log(LogSeverity.Verbose, $"Spent {amount} coins. New Balance: {Coins}", "ECONOMY");
            OnCoinsChanged?.Invoke(Coins);
            return true;
        }
    }

    /// <summary>
    /// Governs premium gem balances.
    /// </summary>
    public class GemManager
    {
        private readonly ISaveService _saveService;
        private readonly ITetribloxLogger _logger;

        public event Action<int>? OnGemsChanged;

        public GemManager(ISaveService save, ITetribloxLogger logger)
        {
            _saveService = save;
            _logger = logger;
        }

        public int Gems => _saveService.CurrentSaveData.Inventory.Gems;

        public void AddGems(int amount)
        {
            _saveService.CurrentSaveData.Inventory.Gems += amount;
            _logger.Log(LogSeverity.Verbose, $"Granted {amount} gems. New Balance: {Gems}", "ECONOMY");
            OnGemsChanged?.Invoke(Gems);
        }

        public bool TrySpendGems(int amount)
        {
            if (Gems < amount) return false;
            _saveService.CurrentSaveData.Inventory.Gems -= amount;
            _logger.Log(LogSeverity.Verbose, $"Spent {amount} gems. New Balance: {Gems}", "ECONOMY");
            OnGemsChanged?.Invoke(Gems);
            return true;
        }
    }

    /// <summary>
    /// Manages level rewards payouts.
    /// </summary>
    public class RewardManager
    {
        private readonly CoinManager _coinManager;
        private readonly GemManager _gemManager;
        private readonly ITetribloxLogger _logger;
        private readonly GameConfiguration _config;

        public RewardManager(CoinManager coin, GemManager gem, ITetribloxLogger logger, GameConfiguration config)
        {
            _coinManager = coin;
            _gemManager = gem;
            _logger = logger;
            _config = config;
        }

        /// <summary>
        /// Grants level victory payouts based on completed ratings. Reads per-star rates from
        /// GameConfiguration so balancing tools have a single source of truth to recommend against.
        /// </summary>
        public void GrantLevelCompletionRewards(int starsEarned)
        {
            int baseCoins = _config.RewardCoinsPerStar * starsEarned;
            int baseGems = _config.RewardGemsPerStar * starsEarned;

            _logger.Log(LogSeverity.Info, $"Granting level completion rewards. Stars: {starsEarned}", "ECONOMY");
            _coinManager.AddCoins(baseCoins);
            _gemManager.AddGems(baseGems);
        }
    }

    /// <summary>
    /// Processes purchases of cosmetic skins and powerups using earned coins/gems.
    /// </summary>
    public class ShopManager
    {
        private readonly CoinManager _coinManager;
        private readonly ISaveService _saveService;
        private readonly ITetribloxLogger _logger;

        public ShopManager(CoinManager coin, ISaveService save, ITetribloxLogger logger)
        {
            _coinManager = coin;
            _saveService = save;
            _logger = logger;
        }

        public bool BuyTheme(string themeId, int cost)
        {
            if (_saveService.CurrentSaveData.Inventory.UnlockedThemes.Contains(themeId))
            {
                _logger.Log(LogSeverity.Warning, $"Theme '{themeId}' is already unlocked.", "SHOP");
                return false;
            }

            if (_coinManager.TrySpendCoins(cost))
            {
                _saveService.CurrentSaveData.Inventory.UnlockedThemes.Add(themeId);
                _logger.Log(LogSeverity.Info, $"Theme '{themeId}' purchased successfully.", "SHOP");
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Handles premium status flags and subscriptions.
    /// </summary>
    public class PremiumManager
    {
        private readonly ITetribloxLogger _logger;
        public bool IsNoAdsUnlocked { get; private set; } = false;

        public PremiumManager(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        public void UnlockNoAds()
        {
            IsNoAdsUnlocked = true;
            _logger.Log(LogSeverity.Info, "Premium: NoAds status activated.", "PREMIUM");
        }
    }
}
