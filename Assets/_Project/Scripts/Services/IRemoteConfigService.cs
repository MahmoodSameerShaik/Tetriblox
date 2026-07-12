using System;

namespace Tetriblox.Services
{
    /// <summary>
    /// Governs remotely-tunable values (economy multipliers, reward amounts, shop prices,
    /// challenge rotation flags, difficulty multipliers) without requiring an app update. The
    /// default implementation reads a local JSON file (the same Resources.Load pattern
    /// GameConfiguration already uses) - a real remote config backend later only needs to
    /// override FetchLatest to populate the same key-value store from a server instead.
    /// </summary>
    public interface IRemoteConfigService
    {
        /// <summary>Refreshes the config values. The local default re-reads the local JSON file.</summary>
        void FetchLatest(Action<bool> onComplete);

        int GetInt(string key, int fallback);
        float GetFloat(string key, float fallback);
        string GetString(string key, string fallback);
        bool GetBool(string key, bool fallback);
    }
}
