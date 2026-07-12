using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Services
{
    [Serializable]
    internal class LocalizationEntry
    {
        public string Key = string.Empty;
        public string Value = string.Empty;
    }

    [Serializable]
    internal class LocalizationSchema
    {
        public List<LocalizationEntry> Entries = new();
    }

    /// <summary>
    /// Real localization backend replacing the identity-passthrough LocalizationServiceStub.
    /// Loads Resources/Localization/{languageCode}.json (flat key/value pairs), mirroring
    /// RemoteConfigManager's Resources.Load&lt;TextAsset&gt; + JsonUtility pattern. Falls back to the
    /// raw key if a translation is missing (never a blank/broken label), and falls back to "en" if
    /// the requested language file doesn't exist at all.
    /// </summary>
    public class JsonLocalizationService : ILocalizationService
    {
        private readonly ITetribloxLogger _logger;
        private readonly Dictionary<string, string> _strings = new();

        public string CurrentLanguage { get; private set; } = "en";

        public JsonLocalizationService(ITetribloxLogger logger)
        {
            _logger = logger;
            LoadLanguage("en");
        }

        public string GetString(string key)
        {
            if (_strings.TryGetValue(key, out string value))
            {
                return value;
            }
            return key;
        }

        public void SetLanguage(string languageCode)
        {
            LoadLanguage(languageCode);
        }

        private void LoadLanguage(string languageCode)
        {
            TextAsset asset = Resources.Load<TextAsset>($"Localization/{languageCode}");
            if (asset == null)
            {
                if (languageCode != "en")
                {
                    _logger.Log(LogSeverity.Warning, $"Localization file for '{languageCode}' not found - falling back to 'en'.", "LOCALIZATION");
                    LoadLanguage("en");
                    return;
                }

                _logger.Log(LogSeverity.Warning, "Localization file for 'en' not found - GetString will fall back to raw keys.", "LOCALIZATION");
                _strings.Clear();
                CurrentLanguage = languageCode;
                return;
            }

            try
            {
                LocalizationSchema schema = JsonUtility.FromJson<LocalizationSchema>(asset.text);
                _strings.Clear();
                if (schema?.Entries != null)
                {
                    foreach (LocalizationEntry entry in schema.Entries)
                    {
                        _strings[entry.Key] = entry.Value;
                    }
                }
                CurrentLanguage = languageCode;
                _logger.Log(LogSeverity.Info, $"Localization: loaded {_strings.Count} strings for '{languageCode}'.", "LOCALIZATION");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, $"Failed to parse localization file for '{languageCode}'", "LOCALIZATION");
            }
        }
    }
}
