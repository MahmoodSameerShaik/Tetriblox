using System;

namespace Tetriblox.Services
{
    /// <summary>Reported when a cloud sync finds server data that differs from local save data - unused by the local/offline default, defined so a real backend integration has a ready shape to report into.</summary>
    public class SyncConflict
    {
        public string Reason { get; }
        public SyncConflict(string reason) => Reason = reason;
    }

    /// <summary>
    /// Governs synchronizing player progress with a remote backend. The default implementation
    /// wraps the existing local ISaveService with no real network calls - gameplay never depends
    /// on this succeeding.
    /// </summary>
    public interface ICloudSaveService
    {
        /// <summary>Pushes local save data to the cloud.</summary>
        void SyncUp(Action<bool> onComplete);

        /// <summary>Pulls save data from the cloud, applying it locally.</summary>
        void SyncDown(Action<bool> onComplete);

        bool IsSyncing { get; }
        DateTime? LastSyncTime { get; }

        /// <summary>Fired when a sync detects local/remote data disagree - never fired by the local default.</summary>
        event Action<SyncConflict>? OnConflictDetected;
    }
}
