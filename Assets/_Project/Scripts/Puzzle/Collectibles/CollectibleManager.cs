using System;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Triggers;

namespace Tetriblox.Puzzle.Collectibles
{
    /// <summary>
    /// Grants rewards for collectible pickups. Board entities publish CollectiblePickedEvent
    /// (via Board.PendingCollectiblePickups, drained by ObstacleManager) - this manager resolves
    /// the definition and hands off to the existing RewardService, the same reward pathway
    /// GameController already uses for level-completion rewards.
    /// </summary>
    public class CollectibleManager
    {
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly RewardService _rewardService;

        public CollectibleManager(IEventBus eventBus, ITetribloxLogger logger, RewardService rewardService)
        {
            _eventBus = eventBus;
            _logger = logger;
            _rewardService = rewardService;

            CollectibleRegistry.EnsureLoaded(logger);
            _eventBus.Subscribe<CollectiblePickedEvent>(OnCollectiblePicked);
        }

        public void Dispose()
        {
            _eventBus.Unsubscribe<CollectiblePickedEvent>(OnCollectiblePicked);
        }

        private void OnCollectiblePicked(CollectiblePickedEvent evt)
        {
            CollectibleDefinition? def = CollectibleRegistry.Get(evt.CollectibleId);
            if (def == null)
            {
                _logger.Log(LogSeverity.Warning, $"Picked up unknown collectible id '{evt.CollectibleId}'.", "COLLECTIBLES");
                return;
            }

            if (Enum.TryParse<RewardType>(def.RewardType, out var rewardType))
            {
                _rewardService.GrantReward(rewardType, def.Id, def.RewardAmount, "Collectible");
            }
            else
            {
                _logger.Log(LogSeverity.Warning, $"Collectible '{def.Id}' has unrecognized RewardType '{def.RewardType}'.", "COLLECTIBLES");
            }
        }
    }
}
