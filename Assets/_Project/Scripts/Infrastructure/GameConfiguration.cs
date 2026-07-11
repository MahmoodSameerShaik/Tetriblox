using System;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Infrastructure
{
    /// <summary>
    /// Global centralized game configuration settings.
    /// Loaded at startup to balance gameplay parameters, timers, and difficulty.
    /// </summary>
    [Serializable]
    public class GameConfiguration
    {
        public int Version = 1;

        // Gameplay timers
        public float DefaultGravityInterval = 1.0f;
        public float LockDelayDuration = 0.5f;
        public int MaxLockDelayResets = 15;

        // Balance parameters
        public int KeyRegenerationSeconds = 300;
        public int RewardCoinsPerStar = 50;
        public int RewardGemsPerStar = 2;

        // Audio levels
        public float SoundVolume = 0.8f;
        public float MusicVolume = 0.6f;

        // Performance targets
        public int TargetFrameRate = 60;
        public bool EnableVsync = false;

        // Graphics/Themes
        public string DefaultTheme = "DefaultTheme";
        public float BaseAnimationDuration = 0.2f;

        // Input deadzones
        public float SwipeThresholdPixels = 50.0f;

        /// <summary>
        /// Provides standard default configuration stubs if file loading fails.
        /// </summary>
        public static GameConfiguration Default => new()
        {
            Version = 1,
            DefaultGravityInterval = 1.0f,
            LockDelayDuration = 0.5f,
            MaxLockDelayResets = 15,
            KeyRegenerationSeconds = 300,
            RewardCoinsPerStar = 50,
            RewardGemsPerStar = 2,
            SoundVolume = 0.8f,
            MusicVolume = 0.6f,
            TargetFrameRate = 60,
            EnableVsync = false,
            DefaultTheme = "DefaultTheme",
            BaseAnimationDuration = 0.25f,
            SwipeThresholdPixels = 40.0f
        };

        /// <summary>
        /// Loads configuration from Resources/Config/game_config.json, mirroring the Economy
        /// system's JSON loading pattern. Falls back to <see cref="Default"/> if the asset is
        /// missing or fails to parse.
        /// </summary>
        public static GameConfiguration LoadFromResources(ITetribloxLogger logger)
        {
            TextAsset asset = Resources.Load<TextAsset>("Config/game_config");
            if (asset != null)
            {
                try
                {
                    GameConfiguration? config = JsonUtility.FromJson<GameConfiguration>(asset.text);
                    if (config != null)
                    {
                        logger.Log(LogSeverity.Info, "Loaded GameConfiguration from Config/game_config.json", "GAME_CONFIG");
                        return config;
                    }
                }
                catch (Exception ex)
                {
                    logger.LogException(ex, "Failed to parse GameConfiguration from game_config.json", "GAME_CONFIG");
                }
            }
            else
            {
                logger.Log(LogSeverity.Warning, "GameConfiguration JSON not found at Config/game_config, falling back to defaults.", "GAME_CONFIG");
            }

            return Default;
        }
    }
}
