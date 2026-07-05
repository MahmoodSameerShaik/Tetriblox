namespace Tetriblox.Services
{
    /// <summary>
    /// Governs text language localization and translation mappings.
    /// </summary>
    public interface ILocalizationService
    {
        /// <summary>
        /// Gets the current language code (e.g. "en", "de").
        /// </summary>
        string CurrentLanguage { get; }

        /// <summary>
        /// Resolves a localization dictionary key into translated string.
        /// </summary>
        string GetString(string key);

        /// <summary>
        /// Configures active UI translation mapping context.
        /// </summary>
        void SetLanguage(string languageCode);
    }
}
