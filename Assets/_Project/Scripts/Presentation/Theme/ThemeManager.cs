using System;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services;

namespace Tetriblox.Presentation.Theme
{
    /// <summary>
    /// Governs visual theme loading and provides layout data to visual presenters.
    /// Gameplay logic has no awareness of active themes.
    /// </summary>
    public class ThemeManager
    {
        private readonly IAssetProvider _assetProvider;
        private readonly ITetribloxLogger _logger;
        private ThemeData? _activeTheme;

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
                _activeTheme.ThemeId = "Fallback";
                OnThemeChanged?.Invoke(_activeTheme);
            });
        }
    }
}
