using System;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services;

namespace Tetriblox.Presentation.Theme
{
    /// <summary>
    /// Supported thematic skins across worlds.
    /// </summary>
    public enum ThemeType
    {
        Default,
        Forest,
        Candy,
        Ice,
        Temple,
        Volcano,
        Space
    }

    /// <summary>
    /// Governs visual theme loading and provides layout data to visual presenters.
    /// Gameplay logic has no awareness of active themes.
    /// </summary>
    public class ThemeManager
    {
        private readonly IAssetProvider _assetProvider;
        private readonly ITetribloxLogger _logger;
        private ThemeData? _activeTheme;

        public ThemeDefinition LoadThemeDefinition(string themeId)
        {
            TextAsset asset = Resources.Load<TextAsset>($"Themes/{themeId}");
            if (asset != null)
            {
                try
                {
                    ThemeDefinition def = JsonUtility.FromJson<ThemeDefinition>(asset.text);
                    if (def != null) return def;
                }
                catch (Exception ex)
                {
                    _logger.LogException(ex, $"Failed to parse ThemeDefinition: {themeId}", "THEME_MANAGER");
                }
            }
            return new ThemeDefinition { ThemeId = themeId };
        }

        /// <summary>
        /// Gets the active visual theme configuration.
        /// </summary>
        public ThemeData? ActiveTheme => _activeTheme;

        /// <summary>
        /// Fires when the active theme is loaded or swapped.
        /// </summary>
        public event Action<ThemeData>? OnThemeChanged;

        /// <summary>
        /// Initializes a new instance of the <see cref="ThemeManager"/> class.
        /// </summary>
        public ThemeManager(IAssetProvider assetProvider, ITetribloxLogger logger)
        {
            _assetProvider = assetProvider;
            _logger = logger;
        }

        public void ApplyTheme(ThemeType type) => ApplyTheme(type.ToString());

        /// <summary>
        /// Requests a theme swap, loading assets via the asset service.
        /// </summary>
        public void ApplyTheme(string themeId)
        {
            _logger.Log(LogSeverity.Info, $"Applying theme: {themeId}", "THEME_MANAGER");

            // Attempt to load the scriptable asset from provider stubs
            _assetProvider.LoadPrefab($"Theme_{themeId}", (prefab) =>
            {
                if (prefab != null)
                {
                    var data = prefab.GetComponent<ThemeData>();
                    if (data != null)
                    {
                        _activeTheme = data;
                        OnThemeChanged?.Invoke(_activeTheme);
                        return;
                    }
                }

                // Fallback dummy theme if load failed to prevent crashes
                _activeTheme = UnityEngine.ScriptableObject.CreateInstance<ThemeData>();
                _activeTheme.ThemeId = themeId;
                OnThemeChanged?.Invoke(_activeTheme);
            });
        }
    }
}
