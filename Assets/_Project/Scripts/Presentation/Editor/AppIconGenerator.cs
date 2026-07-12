#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;

namespace Tetriblox.Editor
{
    /// <summary>
    /// Generates a procedural app icon (a colorful O-tetromino block cluster on a dark gradient
    /// background) matching this project's established "no art tool, procedural sprites"
    /// convention (see GridPresenter/BossHealthBarPresenter's icon-drawing code) and assigns it to
    /// PlayerSettings for every platform's required icon sizes. Menu-triggered in the Editor, and
    /// callable headlessly via -executeMethod for batch-mode release prep, matching
    /// PlayModeVerifier/ReleaseValidator's established convention.
    /// </summary>
    public static class AppIconGenerator
    {
        private const string IconDir = "Assets/_Project/Art/Icons";

        /// <summary>Batch-mode entry point: -executeMethod Tetriblox.Editor.AppIconGenerator.GenerateAndAssign</summary>
        [MenuItem("Tetriblox/Generate App Icon")]
        public static void GenerateAndAssign()
        {
            AssignToAllPlatforms();
            Debug.Log("[AppIconGenerator] App icon generated and assigned to Standalone/Android/iOS.");
        }

        /// <summary>Writes a texture to disk as a real project asset and re-imports it -
        /// PlayerSettings.SetIcons needs an actual asset reference (a valid fileID/guid), not a
        /// transient in-memory Texture2D, or the icon slot serializes as an empty {fileID: 0}.</summary>
        private static Texture2D SaveAsIconAsset(Texture2D icon, int size)
        {
            if (!Directory.Exists(IconDir)) Directory.CreateDirectory(IconDir);
            string path = $"{IconDir}/AppIcon_{size}.png";
            File.WriteAllBytes(path, UnityEngine.ImageConversion.EncodeToPNG(icon));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter? importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path)!;
        }

        private static void AssignToAllPlatforms()
        {
            NamedBuildTarget[] targets =
            {
                NamedBuildTarget.Standalone,
                NamedBuildTarget.Android,
                NamedBuildTarget.iOS,
            };

            // Generate/save each distinct required size once, reused across platforms that share it.
            var savedIconsBySize = new System.Collections.Generic.Dictionary<int, Texture2D>();

            foreach (NamedBuildTarget target in targets)
            {
                int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
                if (sizes.Length == 0) continue;

                Texture2D[] icons = new Texture2D[sizes.Length];
                for (int i = 0; i < sizes.Length; i++)
                {
                    int size = sizes[i];
                    if (!savedIconsBySize.TryGetValue(size, out Texture2D asset))
                    {
                        asset = SaveAsIconAsset(GenerateIconTexture(size), size);
                        savedIconsBySize[size] = asset;
                    }
                    icons[i] = asset;
                }
                PlayerSettings.SetIcons(target, icons, IconKind.Application);
            }
        }

        /// <summary>Draws the icon fresh at the requested size (rather than resizing a master
        /// texture) so every size stays crisp - the drawing algorithm is resolution-independent.</summary>
        private static Texture2D GenerateIconTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            Color bgTop = new Color(0.10f, 0.11f, 0.20f, 1f);
            Color bgBottom = new Color(0.05f, 0.06f, 0.12f, 1f);

            for (int y = 0; y < size; y++)
            {
                float t = (float)y / (size - 1);
                Color rowColor = Color.Lerp(bgBottom, bgTop, t);
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = rowColor;
                }
            }

            // O-tetromino: 2x2 grid of rounded blocks, each a different accent color, matching the
            // game's established UIDesignSystem accent palette.
            Color[] blockColors =
            {
                new Color(0.38f, 0.88f, 1f, 1f),   // cyan (TextAccentCyanColor)
                new Color(1f, 0.8f, 0.2f, 1f),      // gold (TextAccentGoldColor)
                new Color(0.388f, 0.40f, 0.945f, 1f), // indigo (GlowColor base)
                new Color(0.95f, 0.35f, 0.55f, 1f), // magenta
            };

            float margin = size * 0.14f;
            float gap = size * 0.06f;
            float blockSize = (size - margin * 2f - gap) / 2f;
            float cornerRadius = blockSize * 0.22f;

            for (int b = 0; b < 4; b++)
            {
                int col = b % 2;
                int row = b / 2;
                float blockMinX = margin + col * (blockSize + gap);
                float blockMinY = margin + row * (blockSize + gap);
                DrawRoundedBlock(pixels, size, blockMinX, blockMinY, blockSize, cornerRadius, blockColors[b]);
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static void DrawRoundedBlock(Color[] pixels, int texSize, float minX, float minY, float blockSize, float radius, Color color)
        {
            float maxX = minX + blockSize;
            float maxY = minY + blockSize;

            int startX = Mathf.Max(0, Mathf.FloorToInt(minX));
            int endX = Mathf.Min(texSize - 1, Mathf.CeilToInt(maxX));
            int startY = Mathf.Max(0, Mathf.FloorToInt(minY));
            int endY = Mathf.Min(texSize - 1, Mathf.CeilToInt(maxY));

            for (int x = startX; x <= endX; x++)
            {
                for (int y = startY; y <= endY; y++)
                {
                    bool inside = true;

                    // Rounded-corner test: outside the block bounds, or inside a corner circle cutout.
                    if (x < minX + radius && y < minY + radius)
                    {
                        float dx = x - (minX + radius);
                        float dy = y - (minY + radius);
                        if (dx * dx + dy * dy > radius * radius) inside = false;
                    }
                    else if (x > maxX - radius && y < minY + radius)
                    {
                        float dx = x - (maxX - radius);
                        float dy = y - (minY + radius);
                        if (dx * dx + dy * dy > radius * radius) inside = false;
                    }
                    else if (x < minX + radius && y > maxY - radius)
                    {
                        float dx = x - (minX + radius);
                        float dy = y - (maxY - radius);
                        if (dx * dx + dy * dy > radius * radius) inside = false;
                    }
                    else if (x > maxX - radius && y > maxY - radius)
                    {
                        float dx = x - (maxX - radius);
                        float dy = y - (maxY - radius);
                        if (dx * dx + dy * dy > radius * radius) inside = false;
                    }

                    if (!inside) continue;

                    // Subtle top-to-bottom highlight/shadow for a bit of depth, matching
                    // GridPresenter's "beautiful occupied block" gradient technique.
                    float verticalT = Mathf.InverseLerp(minY, maxY, y);
                    Color shaded = Color.Lerp(color * 1.25f, color * 0.85f, verticalT);
                    shaded.a = 1f;

                    pixels[y * texSize + x] = shaded;
                }
            }
        }
    }
}
#endif
