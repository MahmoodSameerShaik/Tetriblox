using System;

namespace Tetriblox.Services
{
    /// <summary>
    /// Governs transactions for in-app purchases and cosmetic unlocks.
    /// </summary>
    public interface IPurchaseService
    {
        /// <summary>
        /// Initiates checkout sequence for a product ID. <paramref name="transactionId"/> uniquely
        /// identifies this specific purchase attempt (distinct from productId, which repeats every
        /// time the same product is bought) - the default implementation rejects a transactionId
        /// it has already processed, guarding against a replayed/duplicated completion callback
        /// granting the same reward twice.
        /// </summary>
        void PurchaseProduct(string productId, string transactionId, Action<bool> onComplete);

        /// <summary>
        /// Restores past receipts (iOS/Android balance syncing).
        /// </summary>
        void RestorePurchases(Action<bool> onComplete);

        /// <summary>True if a transaction id has already been granted and would be rejected as a duplicate.</summary>
        bool IsTransactionProcessed(string transactionId);
    }
}
