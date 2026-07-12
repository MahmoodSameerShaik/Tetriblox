using UnityEngine;
using Tetriblox.Puzzle.Levels;

namespace Tetriblox.Presentation.Theme
{
    /// <summary>
    /// Defines the complete visual identity of a game world.
    /// All visual parameters are here — adding a new world requires only a new WorldTheme entry.
    /// </summary>
    [System.Serializable]
    public class WorldTheme
    {
        public string WorldName;
        public string WorldSubtitle;
        public string NodeStyle = "forest";

        // Sky gradient
        public Color SkyTop;
        public Color SkyBottom;

        // Atmospheric effects
        public Color FogColor;
        public float FogAlpha;

        // Path visual
        public Color PathCompletedColor;
        public Color PathLockedColor;

        // Node glow
        public Color NodeGlowColor;
        public Color NodeCurrentColor;
        public Color NodeBossColor;

        // Stars and accents
        public Color StarColor;
        public Color AmbientParticleColor;

        // Silhouette layers
        public Color SilhouetteFarColor;
        public Color SilhouetteNearColor;

        public WorldTheme(
            string name, string subtitle,
            Color skyTop, Color skyBottom,
            Color fogColor, float fogAlpha,
            Color pathCompleted, Color pathLocked,
            Color nodeGlow, Color nodeCurrent, Color nodeBoss,
            Color starColor, Color ambientParticle,
            Color silhouetteFar, Color silhouetteNear,
            string nodeStyle = "forest")
        {
            WorldName = name;
            WorldSubtitle = subtitle;
            SkyTop = skyTop;
            SkyBottom = skyBottom;
            FogColor = fogColor;
            FogAlpha = fogAlpha;
            PathCompletedColor = pathCompleted;
            PathLockedColor = pathLocked;
            NodeGlowColor = nodeGlow;
            NodeCurrentColor = nodeCurrent;
            NodeBossColor = nodeBoss;
            StarColor = starColor;
            AmbientParticleColor = ambientParticle;
            SilhouetteFarColor = silhouetteFar;
            SilhouetteNearColor = silhouetteNear;
            NodeStyle = nodeStyle;
        }
    }

    /// <summary>
    /// Static registry of all world themes. Adding a new world requires only a new entry here.
    /// </summary>
    public static class WorldThemeRegistry
    {
        private static readonly WorldTheme[] _themes = new WorldTheme[]
        {
            // World 1 — Forest of Beginnings
            new WorldTheme(
                name: "Forest of Beginnings",
                subtitle: "World 1",
                skyTop:      new Color(0.04f, 0.06f, 0.12f, 1f),   // Midnight navy
                skyBottom:   new Color(0.06f, 0.14f, 0.10f, 1f),   // Dark forest green
                fogColor:    new Color(0.45f, 0.78f, 0.52f, 1f),   // Soft sage green
                fogAlpha:    0.10f,
                pathCompleted: new Color(0.18f, 0.75f, 0.42f, 1f), // Emerald path
                pathLocked:    new Color(0.18f, 0.21f, 0.27f, 1f), // Dark stone
                nodeGlow:    new Color(0.22f, 0.90f, 0.55f, 1f),   // Bright green glow
                nodeCurrent: new Color(0.28f, 0.95f, 0.62f, 1f),   // Vivid current green
                nodeBoss:    new Color(1.00f, 0.82f, 0.10f, 1f),   // Gold boss
                starColor:   new Color(1.00f, 0.80f, 0.10f, 1f),   // Gold stars
                ambientParticle: new Color(0.60f, 1.00f, 0.70f, 0.5f), // Soft green particles
                silhouetteFar:  new Color(0.05f, 0.10f, 0.07f, 1f),
                silhouetteNear: new Color(0.04f, 0.08f, 0.05f, 1f)
            ),

            // World 2 — Snowfield Expanse
            new WorldTheme(
                name: "Snowfield Expanse",
                subtitle: "World 2",
                skyTop:      new Color(0.05f, 0.07f, 0.18f, 1f),   // Deep winter blue
                skyBottom:   new Color(0.12f, 0.18f, 0.32f, 1f),   // Ice blue
                fogColor:    new Color(0.75f, 0.88f, 1.00f, 1f),   // Icy white
                fogAlpha:    0.15f,
                pathCompleted: new Color(0.40f, 0.75f, 1.00f, 1f), // Ice blue path
                pathLocked:    new Color(0.20f, 0.24f, 0.35f, 1f),
                nodeGlow:    new Color(0.55f, 0.85f, 1.00f, 1f),
                nodeCurrent: new Color(0.70f, 0.92f, 1.00f, 1f),
                nodeBoss:    new Color(1.00f, 0.82f, 0.10f, 1f),
                starColor:   new Color(1.00f, 0.90f, 0.30f, 1f),
                ambientParticle: new Color(0.80f, 0.92f, 1.00f, 0.5f),
                silhouetteFar:  new Color(0.08f, 0.12f, 0.22f, 1f),
                silhouetteNear: new Color(0.06f, 0.10f, 0.18f, 1f)
            ),

            // World 3 — Desert Ruins
            new WorldTheme(
                name: "Desert Ruins",
                subtitle: "World 3",
                skyTop:      new Color(0.12f, 0.06f, 0.02f, 1f),
                skyBottom:   new Color(0.28f, 0.16f, 0.04f, 1f),
                fogColor:    new Color(0.90f, 0.72f, 0.42f, 1f),
                fogAlpha:    0.12f,
                pathCompleted: new Color(0.90f, 0.65f, 0.20f, 1f),
                pathLocked:    new Color(0.25f, 0.19f, 0.12f, 1f),
                nodeGlow:    new Color(1.00f, 0.75f, 0.25f, 1f),
                nodeCurrent: new Color(1.00f, 0.85f, 0.40f, 1f),
                nodeBoss:    new Color(1.00f, 0.35f, 0.10f, 1f),
                starColor:   new Color(1.00f, 0.80f, 0.10f, 1f),
                ambientParticle: new Color(1.00f, 0.85f, 0.50f, 0.4f),
                silhouetteFar:  new Color(0.14f, 0.09f, 0.04f, 1f),
                silhouetteNear: new Color(0.10f, 0.07f, 0.03f, 1f)
            ),

            // World 4 — Crystal Caverns
            new WorldTheme(
                name: "Crystal Caverns",
                subtitle: "World 4",
                skyTop:      new Color(0.04f, 0.02f, 0.14f, 1f),
                skyBottom:   new Color(0.08f, 0.04f, 0.22f, 1f),
                fogColor:    new Color(0.50f, 0.80f, 1.00f, 1f),
                fogAlpha:    0.18f,
                pathCompleted: new Color(0.38f, 0.85f, 1.00f, 1f),
                pathLocked:    new Color(0.18f, 0.16f, 0.30f, 1f),
                nodeGlow:    new Color(0.55f, 0.90f, 1.00f, 1f),
                nodeCurrent: new Color(0.70f, 0.95f, 1.00f, 1f),
                nodeBoss:    new Color(1.00f, 0.82f, 0.10f, 1f),
                starColor:   new Color(0.90f, 0.95f, 1.00f, 1f),
                ambientParticle: new Color(0.60f, 0.90f, 1.00f, 0.6f),
                silhouetteFar:  new Color(0.06f, 0.04f, 0.16f, 1f),
                silhouetteNear: new Color(0.04f, 0.02f, 0.12f, 1f)
            ),

            // World 5 — Volcano Ridge
            new WorldTheme(
                name: "Volcano Ridge",
                subtitle: "World 5",
                skyTop:      new Color(0.10f, 0.02f, 0.01f, 1f),
                skyBottom:   new Color(0.25f, 0.06f, 0.01f, 1f),
                fogColor:    new Color(1.00f, 0.45f, 0.12f, 1f),
                fogAlpha:    0.15f,
                pathCompleted: new Color(1.00f, 0.40f, 0.10f, 1f),
                pathLocked:    new Color(0.22f, 0.12f, 0.10f, 1f),
                nodeGlow:    new Color(1.00f, 0.55f, 0.15f, 1f),
                nodeCurrent: new Color(1.00f, 0.65f, 0.25f, 1f),
                nodeBoss:    new Color(1.00f, 0.15f, 0.05f, 1f),
                starColor:   new Color(1.00f, 0.75f, 0.20f, 1f),
                ambientParticle: new Color(1.00f, 0.50f, 0.10f, 0.5f),
                silhouetteFar:  new Color(0.14f, 0.04f, 0.01f, 1f),
                silhouetteNear: new Color(0.10f, 0.02f, 0.01f, 1f)
            ),

            // World 6 — Dark Fortress
            new WorldTheme(
                name: "Dark Fortress",
                subtitle: "World 6",
                skyTop:      new Color(0.04f, 0.02f, 0.08f, 1f),
                skyBottom:   new Color(0.08f, 0.04f, 0.16f, 1f),
                fogColor:    new Color(0.42f, 0.22f, 0.72f, 1f),
                fogAlpha:    0.14f,
                pathCompleted: new Color(0.62f, 0.32f, 0.92f, 1f),
                pathLocked:    new Color(0.16f, 0.12f, 0.24f, 1f),
                nodeGlow:    new Color(0.72f, 0.42f, 1.00f, 1f),
                nodeCurrent: new Color(0.85f, 0.55f, 1.00f, 1f),
                nodeBoss:    new Color(1.00f, 0.82f, 0.10f, 1f),
                starColor:   new Color(0.90f, 0.75f, 1.00f, 1f),
                ambientParticle: new Color(0.70f, 0.40f, 1.00f, 0.5f),
                silhouetteFar:  new Color(0.06f, 0.03f, 0.12f, 1f),
                silhouetteNear: new Color(0.04f, 0.02f, 0.08f, 1f)
            ),
        };

        /// <summary>
        /// Gets the theme for a given world number (1-indexed). Clamps to available themes.
        /// </summary>
        public static WorldTheme GetTheme(int worldNumber)
        {
            TextAsset worldAsset = Resources.Load<TextAsset>($"Worlds/world_{worldNumber}");
            WorldDefinition? world = null;
            if (worldAsset != null)
            {
                try
                {
                    world = JsonUtility.FromJson<WorldDefinition>(worldAsset.text);
                }
                catch {}
            }
            
            string themeId = "Forest";
            if (world != null)
            {
                themeId = world.ThemeId;
            }

            TextAsset themeAsset = Resources.Load<TextAsset>($"Themes/{themeId}");
            ThemeDefinition theme = new ThemeDefinition { ThemeId = themeId };
            if (themeAsset != null)
            {
                try
                {
                    theme = JsonUtility.FromJson<ThemeDefinition>(themeAsset.text);
                }
                catch {}
            }

            Color primaryColor = Color.green;
            Color accentColor = Color.cyan;
            ColorUtility.TryParseHtmlString(theme.BoardAccentColorHex, out primaryColor);
            ColorUtility.TryParseHtmlString(theme.HudColorHex, out accentColor);

            Color skyTop = new Color(0.04f, 0.06f, 0.12f, 1f);
            Color skyBottom = primaryColor * 0.4f;
            Color fogColor = accentColor * 0.8f;
            Color pathCompleted = accentColor;
            Color pathLocked = new Color(0.2f, 0.2f, 0.2f, 1f);
            Color nodeGlow = accentColor;
            Color nodeCurrent = Color.white;
            Color nodeBoss = Color.red;
            Color starColor = new Color(1.00f, 0.80f, 0.10f, 1f);
            Color ambientParticle = accentColor;
            Color silhouetteFar = primaryColor * 0.2f;
            Color silhouetteNear = primaryColor * 0.15f;

            return new WorldTheme(
                name: world?.WorldName ?? "World " + worldNumber,
                subtitle: "World " + worldNumber,
                skyTop: skyTop,
                skyBottom: skyBottom,
                fogColor: fogColor,
                fogAlpha: 0.15f,
                pathCompleted: pathCompleted,
                pathLocked: pathLocked,
                nodeGlow: nodeGlow,
                nodeCurrent: nodeCurrent,
                nodeBoss: nodeBoss,
                starColor: starColor,
                ambientParticle: ambientParticle,
                silhouetteFar: silhouetteFar,
                silhouetteNear: silhouetteNear,
                nodeStyle: theme.NodeStyle
            );
        }

        public static int ThemeCount => _themes.Length;
    }
}
