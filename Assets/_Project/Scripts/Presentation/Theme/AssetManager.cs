using System;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services;

namespace Tetriblox.Presentation.Theme
{
    /// <summary>
    /// Implements asset retrieval using standard Unity Resources loading,
    /// serving as a stub for future Unity Addressables migration.
    /// </summary>
    public class AssetManager : IAssetProvider
    {
        private readonly ITetribloxLogger _logger;

        public AssetManager(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        /// <inheritdoc />
        public void LoadSprite(string assetKey, Action<Sprite> onLoaded)
        {
            _logger.Log(LogSeverity.Verbose, $"Resources: Loading Sprite [{assetKey}]", "ASSETS");
            Sprite sprite = Resources.Load<Sprite>($"Themes/Sprites/{assetKey}");
            if (sprite == null)
            {
                _logger.Log(LogSeverity.Warning, $"Sprite not found at paths: Themes/Sprites/{assetKey}", "ASSETS");
                // Fallback mock sprite if null to keep execution safe
                sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), Vector2.zero);
            }
            onLoaded?.Invoke(sprite);
        }

        /// <inheritdoc />
        public void LoadAudio(string assetKey, Action<AudioClip> onLoaded)
        {
            _logger.Log(LogSeverity.Verbose, $"Resources: Loading AudioClip [{assetKey}]", "ASSETS");
            AudioClip clip = Resources.Load<AudioClip>($"Audio/{assetKey}");
            if (clip == null)
            {
                _logger.Log(LogSeverity.Warning, $"AudioClip not found at: Audio/{assetKey}", "ASSETS");
            }
            onLoaded?.Invoke(clip!);
        }

        /// <inheritdoc />
        public void LoadPrefab(string assetKey, Action<GameObject> onLoaded)
        {
            _logger.Log(LogSeverity.Verbose, $"Resources: Loading GameObject Prefab [{assetKey}]", "ASSETS");
            GameObject prefab = Resources.Load<GameObject>($"Prefabs/{assetKey}");
            if (prefab == null)
            {
                _logger.Log(LogSeverity.Warning, $"Prefab not found at: Prefabs/{assetKey}", "ASSETS");
            }
            onLoaded?.Invoke(prefab!);
        }
    }
}
