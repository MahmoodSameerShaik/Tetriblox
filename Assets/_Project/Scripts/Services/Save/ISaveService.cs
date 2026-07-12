namespace Tetriblox.Services.Save
{
    /// <summary>
    /// Service responsible for loading, saving, and verifying player progress and settings.
    /// </summary>
    public interface ISaveService
    {
        /// <summary>
        /// Gets the current loaded player data.
        /// </summary>
        PlayerSaveData CurrentSaveData { get; }

        /// <summary>
        /// Saves the current progress status asynchronously to persistent storage.
        /// </summary>
        void Save();

        /// <summary>
        /// Loads progress data from persistent storage, executing necessary schema upgrades.
        /// </summary>
        void Load();

        /// <summary>
        /// Updates the key regeneration timer and adds keys if intervals have elapsed.
        /// Returns true if key counts were changed.
        /// </summary>
        bool UpdateKeyRegeneration();

        /// <summary>
        /// Deletes the current save data and resets player stats to defaults.
        /// </summary>
        void DeleteSave();

        /// <summary>
        /// Starts a batch scope: nested/repeated <see cref="Save"/> calls made before the matching
        /// <see cref="EndBatch"/> defer their disk write until the batch closes, collapsing a chain
        /// of saves from one logical action (e.g. a level-victory reward cascade) into a single
        /// write of the final accumulated state. Calls outside any batch scope are unaffected and
        /// write immediately exactly as before. Batches may nest; the disk write happens only when
        /// the outermost <see cref="EndBatch"/> returns.
        /// </summary>
        void BeginBatch();

        /// <summary>
        /// Closes a batch scope opened by <see cref="BeginBatch"/>. If this was the outermost scope
        /// and a save was requested during it, performs exactly one real disk write now.
        /// </summary>
        void EndBatch();

        /// <summary>
        /// Number of times this service has actually written the save file to disk. Exposed for
        /// testing/verifying that batching collapses multiple <see cref="Save"/> calls into one write.
        /// </summary>
        int DiskWriteCount { get; }
    }
}
