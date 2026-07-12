using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services;

namespace Tetriblox.Presentation.Theme
{
    /// <summary>
    /// Implements asset retrieval using standard Unity Resources loading,
    /// serving as a stub for future Unity Addressables migration.
    /// Caches every successfully resolved asset by key so repeat requests (e.g. the same theme
    /// sprite/sfx reused across many UI elements) don't re-hit Resources.Load.
    /// </summary>
    public class AssetManager : IAssetProvider
    {
        private readonly ITetribloxLogger _logger;
        private readonly Dictionary<string, Sprite> _spriteCache = new();
        private readonly Dictionary<string, AudioClip> _audioCache = new();
        private readonly Dictionary<string, GameObject> _prefabCache = new();

        /// <summary>Number of times a Resources.Load call was actually made (cache miss). Exposed for testing the cache.</summary>
        public int CacheMissCount { get; private set; }

        public AssetManager(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        /// <inheritdoc />
        public void LoadSprite(string assetKey, Action<Sprite> onLoaded)
        {
            if (_spriteCache.TryGetValue(assetKey, out Sprite cached))
            {
                onLoaded?.Invoke(cached);
                return;
            }

            CacheMissCount++;
            _logger.Log(LogSeverity.Verbose, $"Resources: Loading Sprite [{assetKey}]", "ASSETS");
            Sprite sprite = Resources.Load<Sprite>($"Themes/Sprites/{assetKey}");
            if (sprite == null)
            {
                _logger.Log(LogSeverity.Warning, $"Sprite not found at paths: Themes/Sprites/{assetKey}", "ASSETS");
                // Fallback mock sprite if null to keep execution safe
                sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), Vector2.zero);
            }
            _spriteCache[assetKey] = sprite;
            onLoaded?.Invoke(sprite);
        }

        /// <inheritdoc />
        public void LoadAudio(string assetKey, Action<AudioClip> onLoaded)
        {
            if (_audioCache.TryGetValue(assetKey, out AudioClip cached))
            {
                onLoaded?.Invoke(cached);
                return;
            }

            CacheMissCount++;
            _logger.Log(LogSeverity.Verbose, $"Resources: Loading AudioClip [{assetKey}]", "ASSETS");
            AudioClip clip = Resources.Load<AudioClip>($"Audio/{assetKey}");
            if (clip == null)
            {
                _logger.Log(LogSeverity.Warning, $"AudioClip not found at: Audio/{assetKey}", "ASSETS");
            }
            else
            {
                _audioCache[assetKey] = clip;
            }
            onLoaded?.Invoke(clip!);
        }

        /// <inheritdoc />
        public void LoadPrefab(string assetKey, Action<GameObject> onLoaded)
        {
            if (_prefabCache.TryGetValue(assetKey, out GameObject cached))
            {
                onLoaded?.Invoke(cached);
                return;
            }

            CacheMissCount++;
            _logger.Log(LogSeverity.Verbose, $"Resources: Loading GameObject Prefab [{assetKey}]", "ASSETS");
            GameObject prefab = Resources.Load<GameObject>($"Prefabs/{assetKey}");
            if (prefab == null)
            {
                _logger.Log(LogSeverity.Warning, $"Prefab not found at: Prefabs/{assetKey}", "ASSETS");
            }
            else
            {
                _prefabCache[assetKey] = prefab;
            }
            onLoaded?.Invoke(prefab!);
        }
    }
}
