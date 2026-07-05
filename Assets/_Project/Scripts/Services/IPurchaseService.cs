using System;

namespace Tetriblox.Services
{
    /// <summary>
    /// Governs transactions for in-app purchases and cosmetic unlocks.
    /// </summary>
    public interface IPurchaseService
    {
        /// <summary>
        /// Initiates checkout sequence for a product ID.
        /// </summary>
        void PurchaseProduct(string productId, Action<bool> onComplete);

        /// <summary>
        /// Restores past receipts (iOS/Android balance syncing).
        /// </summary>
        void RestorePurchases(Action<bool> onComplete);
    }
}
