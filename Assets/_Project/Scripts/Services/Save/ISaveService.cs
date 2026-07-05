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
        /// Deletes the current save data and resets player stats to defaults.
        /// </summary>
        void DeleteSave();
    }
}
