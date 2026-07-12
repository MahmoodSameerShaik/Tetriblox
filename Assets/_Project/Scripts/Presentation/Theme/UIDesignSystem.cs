using UnityEngine;
using UnityEngine.UI;

namespace Tetriblox.Presentation.Theme
{
    /// <summary>
    /// Static UI Design System providing centralized color palettes, card/panel styles,
    /// button styling, typography scaling, and spacing/padding tokens.
    /// Every screen in Sprint 3 reuses these styles to guarantee a cohesive commercial finish.
    /// </summary>
    public static class UIDesignSystem
    {
        #region Colors - Card & Panel Styles
        /// <summary>Primary card color (Dark Indigo #1C2038), used for main HUD panels like Score, Next, Hold.</summary>
        public static readonly Color PrimaryCardColor = new Color(0.11f, 0.125f, 0.22f, 1f);
        
        /// <summary>Secondary card color (Dark Indigo-blue #14172B), used for nested or secondary frames.</summary>
        public static readonly Color SecondaryCardColor = new Color(0.08f, 0.09f, 0.17f, 1f);
        
        /// <summary>Popup card color (Dark Indigo #1C2038), used for Victory, Failure, and Level Detail dialogs.</summary>
        public static readonly Color PopupCardColor = new Color(0.11f, 0.125f, 0.22f, 1f);
        
        /// <summary>Dark panel color (Deep Indigo-navy #0E1120), used for deep backgrounds and menu headers.</summary>
        public static readonly Color DarkPanelColor = new Color(0.055f, 0.067f, 0.125f, 1f);
        
        /// <summary>Transparent overlay (#08080C at 78% opacity), used to dim the background behind modal popups.</summary>
        public static readonly Color TransparentOverlayColor = new Color(0.031f, 0.031f, 0.047f, 0.78f);

        /// <summary>Goal card color (Dark Indigo-blue #14172B).</summary>
        public static readonly Color GoalCardColor = new Color(0.08f, 0.09f, 0.17f, 1f);
        #endregion

        #region Colors - Buttons & Accents
        /// <summary>Primary button base color (Royal Purple #6366F1).</summary>
        public static readonly Color PrimaryButtonColor = new Color(0.388f, 0.40f, 0.945f, 1f);
        
        /// <summary>Secondary button base color (Slate-Indigo #252A4A).</summary>
        public static readonly Color SecondaryButtonColor = new Color(0.145f, 0.165f, 0.29f, 1f);
        
        /// <summary>Success button base color (emerald `#10B981`).</summary>
        public static readonly Color SuccessButtonColor = new Color(0.062f, 0.725f, 0.505f, 1f);
        
        /// <summary>Danger button base color (coral red `#EF4444`).</summary>
        public static readonly Color DangerButtonColor = new Color(0.937f, 0.267f, 0.267f, 1f);

        /// <summary>Glow accent color (bright purple-indigo for highlights).</summary>
        public static readonly Color GlowColor = new Color(0.388f, 0.40f, 0.945f, 0.6f);

        /// <summary>Shadow tint color (pure black at 40% opacity).</summary>
        public static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.4f);

        /// <summary>Border accent color (subtle glowing border `#6366F1`).</summary>
        public static readonly Color BorderColor = new Color(0.388f, 0.40f, 0.945f, 0.8f);
        #endregion

        #region Typography Scale
        public const int FontSizeTitle = 48;
        public const int FontSizeHeader = 36;
        public const int FontSizeSubheader = 26;
        public const int FontSizeLabel = 20;
        public const int FontSizeBody = 16;
        public const int FontSizeSmall = 13;

        /// <summary>
        /// Accessibility: set once from PlayerSettings.HighContrastMode. Brightens the shared
        /// secondary/accent text colors below (used across nearly every screen) so enabling it
        /// in Settings propagates everywhere those colors are read, without touching each
        /// presenter individually.
        /// </summary>
        public static bool HighContrastMode = false;

        public static readonly Color TextPrimaryColor = Color.white;
        public static Color TextSecondaryColor => HighContrastMode ? new Color(0.82f, 0.85f, 0.95f, 1f) : new Color(0.545f, 0.576f, 0.776f, 1f);
        public static Color TextAccentGoldColor => HighContrastMode ? new Color(1f, 0.88f, 0.35f, 1f) : new Color(1f, 0.8f, 0.2f, 1f);
        public static readonly Color TextAccentCyanColor = new Color(0.38f, 0.88f, 1f, 1f);
        #endregion

        #region Spacing & Margin Rules
        public const float CornerRadiusLarge = 24f;
        public const float CornerRadiusMedium = 16f;
        public const float CornerRadiusSmall = 10f;

        public const float SpacingLarge = 32f;
        public const float SpacingMedium = 20f;
        public const float SpacingSmall = 12f;

        public const float PaddingLarge = 24f;
        public const float PaddingMedium = 16f;
        public const float PaddingSmall = 10f;

        public const float MarginEdge = 40f;
        #endregion

        #region Rounded Corners Sprites
        private static Sprite? _roundedSpriteLarge;
        private static Sprite? _roundedSpriteMedium;
        private static Sprite? _roundedSpriteSmall;

        public static Sprite GetRoundedSprite(float radius, int width = 128, int height = 128)
        {
            if (radius >= CornerRadiusLarge && _roundedSpriteLarge != null) return _roundedSpriteLarge;
            if (radius >= CornerRadiusMedium && radius < CornerRadiusLarge && _roundedSpriteMedium != null) return _roundedSpriteMedium;
            if (radius < CornerRadiusMedium && _roundedSpriteSmall != null) return _roundedSpriteSmall;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            float r = radius;
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    bool inside = true;
                    if (x < r && y > height - 1 - r)
                    {
                        float dx = x - r;
                        float dy = y - (height - 1 - r);
                        if (dx * dx + dy * dy > r * r) inside = false;
                    }
                    else if (x > width - 1 - r && y > height - 1 - r)
                    {
                        float dx = x - (width - 1 - r);
                        float dy = y - (height - 1 - r);
                        if (dx * dx + dy * dy > r * r) inside = false;
                    }
                    else if (x < r && y < r)
                    {
                        float dx = x - r;
                        float dy = y - r;
                        if (dx * dx + dy * dy > r * r) inside = false;
                    }
                    else if (x > width - 1 - r && y < r)
                    {
                        float dx = x - (width - 1 - r);
                        float dy = y - r;
                        if (dx * dx + dy * dy > r * r) inside = false;
                    }

                    tex.SetPixel(x, y, inside ? Color.white : new Color(0, 0, 0, 0));
                }
            }
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.Tight, new Vector4(r, r, r, r));

            if (radius >= CornerRadiusLarge) _roundedSpriteLarge = sprite;
            else if (radius >= CornerRadiusMedium) _roundedSpriteMedium = sprite;
            else _roundedSpriteSmall = sprite;

            return sprite;
        }

        private static void ApplySlicedSprite(Image image, float radius)
        {
            if (image == null) return;
            image.sprite = GetRoundedSprite(radius);
            image.type = Image.Type.Sliced;
        }
        #endregion

        #region Helper Methods for Styling UI Elements
        /// <summary>
        /// Applies the standard Primary Card visual treatment to an Image component.
        /// </summary>
        public static void StylePrimaryCard(Image image, bool addGloss = false)
        {
            if (image == null) return;
            image.color = PrimaryCardColor;
            ApplySlicedSprite(image, CornerRadiusLarge);
        }

        /// <summary>
        /// Applies the standard Secondary Card visual treatment to an Image component.
        /// </summary>
        public static void StyleSecondaryCard(Image image, bool addGloss = false)
        {
            if (image == null) return;
            image.color = SecondaryCardColor;
            ApplySlicedSprite(image, CornerRadiusMedium);
        }

        /// <summary>
        /// Applies the standard Popup Card treatment.
        /// </summary>
        public static void StylePopupCard(Image image)
        {
            if (image == null) return;
            image.color = PopupCardColor;
            ApplySlicedSprite(image, CornerRadiusLarge);
        }

        /// <summary>
        /// Applies button styling using standard tokens or custom color.
        /// </summary>
        public static void StyleButton(Image image, bool isPrimary = true)
        {
            if (image == null) return;
            image.color = isPrimary ? PrimaryButtonColor : SecondaryButtonColor;
            ApplySlicedSprite(image, CornerRadiusMedium);
        }

        /// <summary>
        /// Applies button styling with a specific action color.
        /// </summary>
        public static void StyleButton(Image image, Color customColor)
        {
            if (image == null) return;
            image.color = customColor;
            ApplySlicedSprite(image, CornerRadiusMedium);
        }

        /// <summary>
        /// Applies the Primary Button color to an Image component.
        /// </summary>
        public static void StylePrimaryButton(Image image)
        {
            if (image == null) return;
            image.color = PrimaryButtonColor;
            ApplySlicedSprite(image, CornerRadiusMedium);
        }

        /// <summary>
        /// Applies the Secondary Button color to an Image component.
        /// </summary>
        public static void StyleSecondaryButton(Image image)
        {
            if (image == null) return;
            image.color = SecondaryButtonColor;
            ApplySlicedSprite(image, CornerRadiusMedium);
        }

        /// <summary>
        /// Applies the Success Button color to an Image component.
        /// </summary>
        public static void StyleSuccessButton(Image image)
        {
            if (image == null) return;
            image.color = SuccessButtonColor;
            ApplySlicedSprite(image, CornerRadiusMedium);
        }

        /// <summary>
        /// Applies the Danger Button color to an Image component.
        /// </summary>
        public static void StyleDangerButton(Image image)
        {
            if (image == null) return;
            image.color = DangerButtonColor;
            ApplySlicedSprite(image, CornerRadiusMedium);
        }

        /// <summary>
        /// Styles text using our standardized typography tokens.
        /// </summary>
        public static void StyleText(Text text, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            if (text == null) return;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
        }
        #endregion

        #region Gradient Texture Generator
        /// <summary>
        /// Generates a vertical gradient Texture2D from bottom color to top color.
        /// Ideal for sky backgrounds and panel fills without external assets.
        /// </summary>
        public static Texture2D MakeGradientTexture(Color bottom, Color top, int width = 2, int height = 256)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                Color c = Color.Lerp(bottom, top, t);
                for (int x = 0; x < width; x++)
                    tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Creates a Sprite from a gradient texture spanning the given rect.
        /// </summary>
        public static Sprite MakeGradientSprite(Color bottom, Color top)
        {
            Texture2D tex = MakeGradientTexture(bottom, top);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// Generates a 3-stop vertical gradient Sprite from bottom to middle to top color.
        /// Used for world map transitions (Forest -> Swamp -> Mountains).
        /// </summary>
        public static Sprite Make3StopGradientSprite(Color bottom, Color middle, Color top, int width = 2, int height = 512)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                Color c;
                if (t < 0.5f)
                {
                    c = Color.Lerp(bottom, middle, t / 0.5f);
                }
                else
                {
                    c = Color.Lerp(middle, top, (t - 0.5f) / 0.5f);
                }
                for (int x = 0; x < width; x++)
                    tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
        }
        #endregion

        #region Procedural Shape Sprite Generators
        private static Sprite? _circleSprite128;
        private static Sprite? _shadowBlobSprite;

        /// <summary>
        /// Returns a cached solid white circle sprite (128px).
        /// Tint via Image.color on the component.
        /// </summary>
        public static Sprite GetCircleSprite(int size = 128)
        {
            if (size == 128 && _circleSprite128 != null) return _circleSprite128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = size * 0.5f;
            float radius = center - 1f;
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    float dx = x - center, dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - Mathf.InverseLerp(radius - 1f, radius + 1f, dist));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            if (size == 128) _circleSprite128 = sprite;
            return sprite;
        }

        /// <summary>
        /// Returns a soft oval shadow blob sprite for node shadows.
        /// </summary>
        public static Sprite GetShadowBlobSprite()
        {
            if (_shadowBlobSprite != null) return _shadowBlobSprite;
            int w = 128, h = 48;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = w * 0.5f, cy = h * 0.5f;
            float rx = w * 0.48f, ry = h * 0.48f;
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist) * 0.6f;
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                }
            tex.Apply();
            _shadowBlobSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _shadowBlobSprite;
        }

        /// <summary>
        /// Generates a faceted gem-circle sprite: circle with subtle inner highlight.
        /// </summary>
        public static Sprite MakeFacetedGemSprite(int size, Color gemColor, Color highlightColor)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = size * 0.5f;
            float outerR = center - 1f;
            float innerR = outerR * 0.55f;

            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    float dx = x - center, dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > outerR) { tex.SetPixel(x, y, Color.clear); continue; }

                    // Facet highlight: top-left quadrant gets a lighter tint
                    float facet = Mathf.Clamp01((center - x + center - y) / (size * 0.7f));
                    Color c = Color.Lerp(gemColor, highlightColor, facet * 0.55f);

                    // Inner glow
                    float innerGlow = Mathf.Clamp01(1f - dist / innerR) * 0.35f;
                    c = Color.Lerp(c, Color.white, innerGlow);

                    // Edge soft falloff
                    float edgeFade = Mathf.Clamp01(1f - Mathf.InverseLerp(outerR - 2f, outerR, dist));
                    c.a = edgeFade;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// Generates a gold boss octagon emblem sprite.
        /// </summary>
        public static Sprite MakeBossEmblemSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = size * 0.5f;
            float outerR = center - 2f;
            float cut = outerR * 0.414f; // 45-deg cut for octagon

            Color goldInner = new Color(1.00f, 0.90f, 0.30f, 1f);
            Color goldOuter = new Color(0.85f, 0.60f, 0.05f, 1f);

            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    float dx = Mathf.Abs(x - center), dy = Mathf.Abs(y - center);
                    // Octagon: inside rectangle AND inside diagonal cuts
                    bool inRect = dx <= outerR && dy <= outerR;
                    bool inDiag = dx + dy <= outerR + cut;
                    if (!inRect || !inDiag) { tex.SetPixel(x, y, Color.clear); continue; }

                    float dist = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    float t = dist / outerR;
                    Color c = Color.Lerp(goldInner, goldOuter, t);
                    float edgeFade = Mathf.Clamp01(1f - Mathf.InverseLerp(outerR - 3f, outerR, dist));
                    c.a = edgeFade;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// Generates a dark stone hexagon sprite for locked nodes.
        /// </summary>
        public static Sprite MakeLockedNodeSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float cx = size * 0.5f, cy = size * 0.5f;
            float r = size * 0.46f;
            Color stoneColor = new Color(0.16f, 0.18f, 0.23f, 1f);
            Color stoneDark  = new Color(0.10f, 0.12f, 0.16f, 1f);

            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    float dx = x - cx, dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    // Hexagon approximation using circle + flat sides
                    float angle = Mathf.Atan2(dy, dx);
                    float hexR = r * Mathf.Cos(Mathf.PI / 6f) / Mathf.Cos(Mathf.Repeat(angle, Mathf.PI / 3f) - Mathf.PI / 6f);
                    if (dist > hexR) { tex.SetPixel(x, y, Color.clear); continue; }

                    float t = dist / hexR;
                    Color c = Color.Lerp(stoneColor, stoneDark, t);
                    float edgeFade = Mathf.Clamp01(1f - Mathf.InverseLerp(hexR - 2f, hexR, dist));
                    c.a = edgeFade;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
        #endregion

        #region Node Stylers
        /// <summary>Styles a world map locked node Image.</summary>
        public static void StyleLockedNode(Image img)
        {
            if (img == null) return;
            img.sprite = MakeLockedNodeSprite(96);
            img.type = Image.Type.Simple;
            img.color = Color.white;
        }

        /// <summary>Styles a world map unlocked/completed node Image with theme color.</summary>
        public static void StyleUnlockedNode(Image img, Color themeColor)
        {
            if (img == null) return;
            img.sprite = MakeFacetedGemSprite(96, themeColor * 0.7f, themeColor);
            img.type = Image.Type.Simple;
            img.color = Color.white;
        }

        /// <summary>Styles the current active node Image with theme color.</summary>
        public static void StyleCurrentNode(Image img, Color themeColor)
        {
            if (img == null) return;
            img.sprite = MakeFacetedGemSprite(120, themeColor * 0.65f, themeColor * 1.15f);
            img.type = Image.Type.Simple;
            img.color = Color.white;
        }

        /// <summary>Styles a boss node Image with gold emblem.</summary>
        public static void StyleBossNode(Image img)
        {
            if (img == null) return;
            img.sprite = MakeBossEmblemSprite(128);
            img.type = Image.Type.Simple;
            img.color = Color.white;
        }

        /// <summary>Styles a shadow blob Image under a node.</summary>
        public static void StyleShadowBlob(Image img)
        {
            if (img == null) return;
            img.sprite = GetShadowBlobSprite();
            img.type = Image.Type.Simple;
            img.color = new Color(0f, 0f, 0f, 0.35f);
        }
        #endregion

        #region Ghost Button
        /// <summary>
        /// Styles a button as a transparent ghost variant (outline only).
        /// </summary>
        public static void StyleGhostButton(Image img, Color outlineColor)
        {
            if (img == null) return;
            img.color = new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.12f);
            ApplySlicedSprite(img, CornerRadiusMedium);
        }
        #endregion

        #region Typography Helpers
        /// <summary>Applies title typography tokens to a Text component.</summary>
        public static void ApplyTitle(Text t, Font font)
        {
            if (t == null) return;
            t.font = font;
            t.fontSize = FontSizeTitle;
            t.color = TextPrimaryColor;
            t.alignment = TextAnchor.MiddleCenter;
        }

        /// <summary>Applies body typography tokens to a Text component.</summary>
        public static void ApplyBody(Text t, Font font)
        {
            if (t == null) return;
            t.font = font;
            t.fontSize = FontSizeBody;
            t.color = TextSecondaryColor;
            t.alignment = TextAnchor.MiddleCenter;
        }

        /// <summary>Applies label typography tokens to a Text component with optional color override.</summary>
        public static void ApplyLabel(Text t, Font font, Color? color = null)
        {
            if (t == null) return;
            t.font = font;
            t.fontSize = FontSizeLabel;
            t.color = color ?? TextSecondaryColor;
            t.alignment = TextAnchor.MiddleCenter;
        }
        #endregion
    }
}
