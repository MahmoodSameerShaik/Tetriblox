using System;

namespace Tetriblox.Presentation.Theme
{
    /// <summary>
    /// Data structure representing a visual theme loaded from JSON or configured in-memory.
    /// Decouples visual elements from gameplay code.
    /// </summary>
    [Serializable]
    public class ThemeDefinition
    {
        public string ThemeId = "Default";
        public string BackgroundSpritePath = "Textures/Backgrounds/Forest";
        public string AmbientParticlePreset = "Leaves";
        public string HudColorHex = "#FFFFFF";
        public string MapColorHex = "#FFFFFF";
        public string NodeStyle = "forest"; // forest, crystal, ruins, frozen, volcano
        public string BoardAccentColorHex = "#00FF00";
        public string VictoryThemeMusicId = "victory_default";
        public string FailureThemeMusicId = "failure_default";
        public string MusicId = "music_world_1";
    }
}
