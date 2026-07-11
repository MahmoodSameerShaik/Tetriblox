#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Tetriblox.LevelValidation.Validation;
using Tetriblox.Puzzle.Levels;

namespace Tetriblox.Presentation.Editor
{
    /// <summary>
    /// Developer-only dashboard reporting content-production health across every world/level:
    /// counts, validation status, difficulty distribution, boss coverage, objective mix.
    /// Reads directly from disk (project-relative paths) rather than through Resources.Load,
    /// since it needs to enumerate files the Resources API can't list.
    /// </summary>
    public class ContentDashboardWindow : EditorWindow
    {
        private class LevelReport
        {
            public string LevelId = string.Empty;
            public string WorldId = string.Empty;
            public bool IsValid;
            public string ValidationMessage = string.Empty;
            public int DifficultyScore;
            public bool HasBoss;
        }

        private List<WorldDefinition> _worlds = new();
        private List<LevelReport> _levelReports = new();
        private Vector2 _scrollPos;
        private bool _hasScanned;

        [MenuItem("Tetriblox/Content Dashboard")]
        public static void ShowWindow()
        {
            GetWindow<ContentDashboardWindow>("Content Dashboard");
        }

        private void OnGUI()
        {
            GUILayout.Label("Tetriblox Content Dashboard", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (GUILayout.Button("Scan All Worlds & Levels"))
            {
                Scan();
            }

            if (!_hasScanned)
            {
                EditorGUILayout.HelpBox("Click Scan to analyze all world and level content.", MessageType.Info);
                return;
            }

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            DrawSummary();
            DrawPerWorldBreakdown();
            DrawObjectiveDistribution();
            DrawInvalidLevels();
            EditorGUILayout.EndScrollView();
        }

        private void Scan()
        {
            _worlds = LoadAllWorldsFromDisk();
            _levelReports = new List<LevelReport>();

            var validator = new LevelValidator();
            foreach (var world in _worlds)
            {
                foreach (var levelId in world.LevelIds)
                {
                    string path = Path.Combine(Application.dataPath, "Resources", "Levels", world.WorldId, $"{levelId}.json");
                    if (!File.Exists(path))
                    {
                        _levelReports.Add(new LevelReport { LevelId = levelId, WorldId = world.WorldId, IsValid = false, ValidationMessage = "File not found on disk." });
                        continue;
                    }

                    string json = File.ReadAllText(path);
                    bool isValid = validator.ValidateLevel(json, out string message);

                    int difficultyScore = 0;
                    bool hasBoss = false;
                    try
                    {
                        var level = JsonUtility.FromJson<LevelDefinition>(json);
                        if (level != null)
                        {
                            difficultyScore = DifficultyAnalyzer.Analyze(level).DifficultyScore;
                            hasBoss = level.Boss != null && !string.IsNullOrEmpty(level.Boss.BossType);
                        }
                    }
                    catch
                    {
                        // Parse already failed validation above if the JSON is malformed; leave defaults.
                    }

                    _levelReports.Add(new LevelReport
                    {
                        LevelId = levelId,
                        WorldId = world.WorldId,
                        IsValid = isValid,
                        ValidationMessage = message,
                        DifficultyScore = difficultyScore,
                        HasBoss = hasBoss
                    });
                }
            }

            _hasScanned = true;
        }

        private static List<WorldDefinition> LoadAllWorldsFromDisk()
        {
            var result = new List<WorldDefinition>();
            string worldsFolder = Path.Combine(Application.dataPath, "Resources", "Worlds");
            if (!Directory.Exists(worldsFolder)) return result;

            foreach (string file in Directory.GetFiles(worldsFolder, "world_*.json"))
            {
                try
                {
                    var world = JsonUtility.FromJson<WorldDefinition>(File.ReadAllText(file));
                    if (world != null && !string.IsNullOrEmpty(world.WorldId))
                    {
                        result.Add(world);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ContentDashboard] Failed to parse {file}: {ex.Message}");
                }
            }
            return result.OrderBy(w => w.WorldId).ToList();
        }

        private void DrawSummary()
        {
            int totalLevels = _levelReports.Count;
            int validLevels = _levelReports.Count(r => r.IsValid);
            int bossLevels = _levelReports.Count(r => r.HasBoss);
            float avgDifficulty = totalLevels > 0 ? (float)_levelReports.Average(r => r.DifficultyScore) : 0f;

            EditorGUILayout.LabelField("Summary", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Total Worlds: {_worlds.Count}");
            EditorGUILayout.LabelField($"Total Levels: {totalLevels}");
            EditorGUILayout.LabelField($"Validation: {validLevels}/{totalLevels} passing ({(totalLevels > 0 ? (float)validLevels / totalLevels : 0f):P0})");
            EditorGUILayout.LabelField($"Boss Coverage: {bossLevels} levels have a configured boss");
            EditorGUILayout.LabelField($"Average Difficulty: {avgDifficulty:F1}/10");
            EditorGUILayout.Space();
        }

        private void DrawPerWorldBreakdown()
        {
            EditorGUILayout.LabelField("Per-World Breakdown", EditorStyles.boldLabel);
            foreach (var world in _worlds)
            {
                var worldLevels = _levelReports.Where(r => r.WorldId == world.WorldId).ToList();
                int valid = worldLevels.Count(r => r.IsValid);
                float avgDiff = worldLevels.Count > 0 ? (float)worldLevels.Average(r => r.DifficultyScore) : 0f;
                EditorGUILayout.LabelField($"{world.WorldId} ({world.WorldName}): {worldLevels.Count} levels, {valid} valid, avg difficulty {avgDiff:F1}");
            }
            EditorGUILayout.Space();
        }

        private void DrawObjectiveDistribution()
        {
            EditorGUILayout.LabelField("Objective Type Distribution", EditorStyles.boldLabel);
            var counts = new Dictionary<string, int>();
            foreach (var world in _worlds)
            {
                foreach (var levelId in world.LevelIds)
                {
                    string path = Path.Combine(Application.dataPath, "Resources", "Levels", world.WorldId, $"{levelId}.json");
                    if (!File.Exists(path)) continue;
                    try
                    {
                        var level = JsonUtility.FromJson<LevelDefinition>(File.ReadAllText(path));
                        if (level?.Objectives == null) continue;
                        foreach (var obj in level.Objectives)
                        {
                            counts.TryGetValue(obj.Type, out int c);
                            counts[obj.Type] = c + 1;
                        }
                    }
                    catch { /* already reported in validation pass */ }
                }
            }
            foreach (var kvp in counts.OrderByDescending(k => k.Value))
            {
                EditorGUILayout.LabelField($"{kvp.Key}: {kvp.Value}");
            }
            EditorGUILayout.Space();
        }

        private void DrawInvalidLevels()
        {
            var invalid = _levelReports.Where(r => !r.IsValid).ToList();
            EditorGUILayout.LabelField($"Invalid Levels ({invalid.Count})", EditorStyles.boldLabel);
            foreach (var r in invalid)
            {
                EditorGUILayout.HelpBox($"{r.WorldId}/{r.LevelId}: {r.ValidationMessage}", MessageType.Warning);
            }
        }
    }
}
#endif
