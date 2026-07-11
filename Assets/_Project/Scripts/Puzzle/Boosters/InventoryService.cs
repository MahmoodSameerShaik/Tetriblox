using System.Collections.Generic;
using Tetriblox.Services.Save;

namespace Tetriblox.Puzzle.Boosters
{
    public interface IInventoryService
    {
        int GetBoosterCount(string boosterId);
        bool CanUseBooster(string boosterId);
        void ConsumeBooster(string boosterId, string source = "Gameplay");
        void AddBooster(string boosterId, int amount, string source = "Reward");
        bool BuyBoosterWithCoins(string boosterId);
        bool BuyBoosterWithGems(string boosterId);
        void RecordUsageStatistics(string boosterId);
    }

    public class InventoryService : IInventoryService
    {
        private readonly ISaveService _saveService;
        private readonly Infrastructure.Logging.ITetribloxLogger _logger;

        public InventoryService(ISaveService saveService, Infrastructure.Logging.ITetribloxLogger logger)
        {
            _saveService = saveService;
            _logger = logger;
        }

        public int GetBoosterCount(string boosterId)
        {
            var state = GetState(boosterId);
            return state != null ? state.Count : 0;
        }

        public bool CanUseBooster(string boosterId)
        {
            var state = GetState(boosterId);
            return state != null && state.Unlocked && state.Count > 0;
        }

        public void ConsumeBooster(string boosterId, string source = "Gameplay")
        {
            var state = GetState(boosterId);
            if (state != null && state.Count > 0)
            {
                state.Count--;
                state.Used++;
                
                // Log analytical stats inside GameStatistics
                var stats = _saveService.CurrentSaveData?.Statistics;
                if (stats != null)
                {
                    stats.TotalPowerupsUsed++;
                    if (boosterId == "Hammer") stats.HammerUsed++;
                    else if (boosterId == "Bomb") stats.BombsUsed++;
                    else if (boosterId == "Hint") stats.HintsUsed++;
                    else if (boosterId == "Undo") stats.UndoUsed++;
                }

                _saveService.Save();
                _logger.Log(Infrastructure.Logging.LogSeverity.Info, $"[INVENTORY] Consumed booster {boosterId}. Remaining: {state.Count}", "INVENTORY");
            }
        }

        public void AddBooster(string boosterId, int amount, string source = "Reward")
        {
            var state = GetState(boosterId);
            if (state != null)
            {
                state.Count += amount;
                state.Owned += amount;
                state.FreeGiven += amount;
                state.RewardSource = source;
                _saveService.Save();
                _logger.Log(Infrastructure.Logging.LogSeverity.Info, $"[INVENTORY] Added {amount} to booster {boosterId}. Total: {state.Count}", "INVENTORY");
            }
        }

        public bool BuyBoosterWithCoins(string boosterId)
        {
            var def = BoosterDatabase.Get(boosterId);
            var state = GetState(boosterId);
            var inv = _saveService.CurrentSaveData?.Inventory;
            if (def != null && state != null && inv != null && inv.Coins >= def.CoinCost)
            {
                inv.Coins -= def.CoinCost;
                state.Count++;
                state.Owned++;
                state.Purchased++;
                state.CoinsSpent += def.CoinCost;
                
                var stats = _saveService.CurrentSaveData?.Statistics;
                if (stats != null) stats.TotalCoins += def.CoinCost;

                _saveService.Save();
                _logger.Log(Infrastructure.Logging.LogSeverity.Info, $"[INVENTORY] Purchased booster {boosterId} for {def.CoinCost} coins.", "INVENTORY");
                return true;
            }
            return false;
        }

        public bool BuyBoosterWithGems(string boosterId)
        {
            var def = BoosterDatabase.Get(boosterId);
            var state = GetState(boosterId);
            var inv = _saveService.CurrentSaveData?.Inventory;
            if (def != null && state != null && inv != null && inv.Gems >= def.GemCost)
            {
                inv.Gems -= def.GemCost;
                state.Count++;
                state.Owned++;
                state.Purchased++;
                state.GemsSpent += def.GemCost;

                _saveService.Save();
                _logger.Log(Infrastructure.Logging.LogSeverity.Info, $"[INVENTORY] Purchased booster {boosterId} for {def.GemCost} gems.", "INVENTORY");
                return true;
            }
            return false;
        }

        public void RecordUsageStatistics(string boosterId)
        {
            var state = GetState(boosterId);
            if (state != null)
            {
                state.Used++;
                _saveService.Save();
            }
        }

        private BoosterSaveState? GetState(string boosterId)
        {
            var inv = _saveService.CurrentSaveData?.Inventory;
            if (inv == null || inv.Boosters == null) return null;
            return inv.Boosters.Find(b => b.BoosterId == boosterId);
        }
    }
}
