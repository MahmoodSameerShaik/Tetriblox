namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Shared step content for both the first-time <see cref="TutorialPresenter"/> (gated, shown
    /// once) and the always-available <see cref="HowToPlayPresenter"/> (static reference) - one
    /// source of truth for the "how to play" text instead of duplicating it in two places.
    /// Stores localization keys (resolved via ILocalizationService.GetString), not raw text - the
    /// English text lives in Resources/Localization/en.json alongside the other languages.
    /// </summary>
    public static class TutorialContent
    {
        public struct Step
        {
            public string TitleKey;
            public string BodyKey;

            public Step(string titleKey, string bodyKey)
            {
                TitleKey = titleKey;
                BodyKey = bodyKey;
            }
        }

        public static readonly Step[] Steps =
        {
            new Step("tutorial.move.title", "tutorial.move.body"),
            new Step("tutorial.rotate.title", "tutorial.rotate.body"),
            new Step("tutorial.drop.title", "tutorial.drop.body"),
            new Step("tutorial.hold.title", "tutorial.hold.body"),
            new Step("tutorial.clearlines.title", "tutorial.clearlines.body"),
            new Step("tutorial.objectives.title", "tutorial.objectives.body"),
        };
    }
}
