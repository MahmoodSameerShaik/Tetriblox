#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Tetriblox.Puzzle.Levels;

namespace Tetriblox.Editor
{
    /// <summary>
    /// Development-build-only sanity check for missing configs/assets that would otherwise only
    /// surface as a silent runtime fallback (or a broken screen) deep in gameplay. Menu-triggered
    /// in the Editor, and callable headlessly via -executeMethod for CI, matching
    /// PlayModeVerifier's established convention. Purely additive/read-only - cannot affect a real
    /// build, and does not require entering Play Mode (unlike PlayModeVerifier).
    /// </summary>
    public static class ReleaseValidator
    {
        private static readonly string[] SupportedLanguages = { "en", "es" };

        [MenuItem("Tetriblox/Validate Release Readiness")]
        public static void RunFromMenu()
        {
            (List<string> errors, List<string> warnings) = Validate();

            foreach (string w in warnings) Debug.LogWarning($"[ReleaseValidator] {w}");
            foreach (string e in errors) Debug.LogError($"[ReleaseValidator] {e}");

            string summary = $"ReleaseValidator: {errors.Count} error(s), {warnings.Count} warning(s).";
            Debug.Log(summary);
            EditorUtility.DisplayDialog("Release Validator", summary + (errors.Count == 0 ? "\n\nNo blocking issues found." : "\n\nSee Console for details."), "OK");
        }

        /// <summary>Batch-mode entry point: -executeMethod Tetriblox.Editor.ReleaseValidator.RunHeadless</summary>
        public static void RunHeadless()
        {
            (List<string> errors, List<string> warnings) = Validate();

            foreach (string w in warnings) Debug.LogWarning($"[ReleaseValidator] {w}");
            foreach (string e in errors) Debug.LogError($"[ReleaseValidator] {e}");

            if (errors.Count == 0)
            {
                Debug.Log($"VERIFY_RESULT: PASS - ReleaseValidator found 0 errors, {warnings.Count} warning(s).");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"VERIFY_RESULT: FAIL - ReleaseValidator found {errors.Count} error(s).");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Runs every check and returns (errors, warnings). Errors are missing things
        /// that would break gameplay/UX for the player; warnings are worth knowing about but
        /// non-blocking (e.g. a fallback exists).</summary>
        public static (List<string> Errors, List<string> Warnings) Validate()
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            CheckCoreConfigs(errors);
            CheckWorldLevelReferences(errors, warnings);
            CheckFonts(warnings);
            CheckLocalizationFiles(errors);

            return (errors, warnings);
        }

        private static void CheckCoreConfigs(List<string> errors)
        {
            CheckTextAssetExists("Config/game_config", errors, "GameConfiguration");
            CheckTextAssetExists("Economy/economy", errors, "Economy config");
            CheckTextAssetExists("RemoteConfig/remote_config", errors, "Remote config");
        }

        private static void CheckTextAssetExists(string resourcePath, List<string> errors, string label)
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                errors.Add($"{label} missing at Resources/{resourcePath}.json");
            }
        }

        private static void CheckWorldLevelReferences(List<string> errors, List<string> warnings)
        {
            bool foundAnyWorld = false;
            for (int i = 1; i <= 100; i++)
            {
                TextAsset worldAsset = Resources.Load<TextAsset>($"Worlds/world_{i}");
                if (worldAsset == null)
                {
                    // Worlds are numbered contiguously from 1 - the first miss ends the scan.
                    break;
                }
                foundAnyWorld = true;

                WorldDefinition? world;
                try
                {
                    world = JsonUtility.FromJson<WorldDefinition>(worldAsset.text);
                }
                catch (Exception ex)
                {
                    errors.Add($"Worlds/world_{i}.json failed to parse: {ex.Message}");
                    continue;
                }

                if (world?.LevelIds == null) continue;

                foreach (string levelId in world.LevelIds)
                {
                    TextAsset levelAsset = Resources.Load<TextAsset>($"Levels/{world.WorldId}/{levelId}");
                    if (levelAsset == null)
                    {
                        errors.Add($"World '{world.WorldId}' references level '{levelId}' but Resources/Levels/{world.WorldId}/{levelId}.json is missing.");
                    }
                }

                if (!string.IsNullOrEmpty(world.BossLevelId) && !world.LevelIds.Contains(world.BossLevelId))
                {
                    warnings.Add($"World '{world.WorldId}' has BossLevelId '{world.BossLevelId}' that isn't in its own LevelIds list.");
                }
            }

            if (!foundAnyWorld)
            {
                errors.Add("No world definitions found at all (Resources/Worlds/world_1.json missing).");
            }
        }

        private static void CheckFonts(List<string> warnings)
        {
            CheckFontExists("Fonts/Outfit-Bold", warnings, "Outfit-Bold");
            CheckFontExists("Fonts/Outfit-Regular", warnings, "Outfit-Regular");
        }

        private static void CheckFontExists(string resourcePath, List<string> warnings, string label)
        {
            Font asset = Resources.Load<Font>(resourcePath);
            if (asset == null)
            {
                // Warning, not error: every presenter's GetBestFont() already falls back to a
                // built-in Unity font when this is missing, so it's a visual-quality regression,
                // not a broken screen.
                warnings.Add($"{label} font missing at Resources/{resourcePath} - presenters will fall back to a built-in font.");
            }
        }

        private static void CheckLocalizationFiles(List<string> errors)
        {
            foreach (string lang in SupportedLanguages)
            {
                TextAsset asset = Resources.Load<TextAsset>($"Localization/{lang}");
                if (asset == null)
                {
                    errors.Add($"Localization file missing for supported language '{lang}' (Resources/Localization/{lang}.json) - Settings offers this language but it has no strings.");
                }
            }
        }
    }
}
#endif
