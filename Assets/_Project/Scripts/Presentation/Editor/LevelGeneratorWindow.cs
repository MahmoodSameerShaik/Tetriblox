#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using Tetriblox.Gameplay.Board;
using Tetriblox.Puzzle.Levels;

namespace Tetriblox.Presentation.Editor
{
    /// <summary>
    /// Developer-only Unity Editor utility for level templating, duplication, validation, and layout preview.
    /// </summary>
    public class LevelGeneratorWindow : EditorWindow
    {
        private int _worldIndex = 1;
        private int _levelIndex = 1;
        private string _levelName = "New Level Stage";
        private string _difficultyTier = "Normal";
        private int _targetScore = 1500;
        private int _timeLimit = 0;
        private bool _allowBoosters = true;
        
        private string _validateResult = "";
        private LevelDefinition? _previewLevel;

        [MenuItem("Tetriblox/Level Generator")]
        public static void ShowWindow()
        {
            GetWindow<LevelGeneratorWindow>("Level Generator");
        }

        private void OnGUI()
        {
            GUILayout.Label("Tetriblox Level Content Generator", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            _worldIndex = EditorGUILayout.IntSlider("World Index (1-5)", _worldIndex, 1, 5);
            _levelIndex = EditorGUILayout.IntSlider("Level Index (1-25)", _levelIndex, 1, 25);
            _levelName = EditorGUILayout.TextField("Level Name", _levelName);
            
            string[] difficulties = { "Easy", "Normal", "Hard", "Expert", "Boss" };
            int diffIdx = Array.IndexOf(difficulties, _difficultyTier);
            if (diffIdx < 0) diffIdx = 1;
            diffIdx = EditorGUILayout.Popup("Difficulty Tier", diffIdx, difficulties);
            _difficultyTier = difficulties[diffIdx];

            _targetScore = EditorGUILayout.IntField("Target Score", _targetScore);
            _timeLimit = EditorGUILayout.IntField("Time Limit (sec, 0=inf)", _timeLimit);
            _allowBoosters = EditorGUILayout.Toggle("Allow Boosters", _allowBoosters);

            EditorGUILayout.Space();

            if (GUILayout.Button("Generate Level Template"))
            {
                GenerateTemplate();
            }

            if (GUILayout.Button("Validate Current Level"))
            {
                ValidateLevel();
            }

            if (GUILayout.Button("Preview Selected Board"))
            {
                LoadLevelForPreview();
            }

            EditorGUILayout.Space();
            if (!string.IsNullOrEmpty(_validateResult))
            {
                EditorGUILayout.HelpBox(_validateResult, MessageType.Info);
            }

            if (_previewLevel != null)
            {
                GUILayout.Label($"Board Preview: {_previewLevel.Id}", EditorStyles.boldLabel);
                DrawBoardPreview();
            }
        }

        private void GenerateTemplate()
        {
            string folderPath = $"/Users/mahmoodsameershaik/Desktop/Tetriblox/Assets/Resources/Levels/world_{_worldIndex}";
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            string levelId = $"level_{_worldIndex}_{_levelIndex:02d}";
            var levelDef = new LevelDefinition
            {
                Id = levelId,
                WorldId = $"world_{_worldIndex}",
                DifficultyTier = _difficultyTier,
                TimeLimit = _timeLimit,
                AllowBoostersInLevel = _allowBoosters,
                Version = 1,
                Metadata = new LevelMetadata
                {
                    Name = _levelName,
                    Difficulty = _difficultyTier,
                    TargetScore = _targetScore,
                    Star1Threshold = Mathf.RoundToInt(_targetScore * 0.5f),
                    Star2Threshold = _targetScore,
                    Star3Threshold = Mathf.RoundToInt(_targetScore * 1.5f)
                },
                BoardConfig = BoardConfiguration.Default,
                Objectives = new List<ObjectiveConfig>
                {
                    new ObjectiveConfig { Type = "ClearLines", TargetValue = 15 }
                }
            };

            string json = JsonUtility.ToJson(levelDef, true);
            string filePath = Path.Combine(folderPath, $"{levelId}.json");
            File.WriteAllText(filePath, json);
            AssetDatabase.Refresh();

            _validateResult = $"Generated template successfully at: {filePath}";
        }

        private void ValidateLevel()
        {
            string levelId = $"level_{_worldIndex}_{_levelIndex:02d}";
            string path = $"/Users/mahmoodsameershaik/Desktop/Tetriblox/Assets/Resources/Levels/world_{_worldIndex}/{levelId}.json";
            
            if (!File.Exists(path))
            {
                _validateResult = $"Validation Error: File {path} does not exist.";
                return;
            }

            try
            {
                string json = File.ReadAllText(path);
                var level = JsonUtility.FromJson<LevelDefinition>(json);
                if (level == null || string.IsNullOrEmpty(level.Id))
                {
                    _validateResult = "Validation Error: Deserialized object has null or empty ID.";
                    return;
                }

                if (level.Objectives.Count == 0)
                {
                    _validateResult = "Validation Warning: Level contains 0 objectives.";
                    return;
                }

                _validateResult = $"Level {levelId} is VALID.\nObjectives: {level.Objectives.Count}, Target Score: {level.Metadata.TargetScore}";
            }
            catch (Exception ex)
            {
                _validateResult = $"Validation Error during parse: {ex.Message}";
            }
        }

        private void LoadLevelForPreview()
        {
            string levelId = $"level_{_worldIndex}_{_levelIndex:02d}";
            string path = $"/Users/mahmoodsameershaik/Desktop/Tetriblox/Assets/Resources/Levels/world_{_worldIndex}/{levelId}.json";
            
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path);
                    _previewLevel = JsonUtility.FromJson<LevelDefinition>(json);
                }
                catch
                {
                    _previewLevel = null;
                }
            }
            else
            {
                _previewLevel = null;
                _validateResult = $"Could not load preview. File {path} not found.";
            }
        }

        private void DrawBoardPreview()
        {
            if (_previewLevel == null) return;

            // Simple editor grid drawing
            int width = _previewLevel.BoardConfig.Width;
            int height = _previewLevel.BoardConfig.Height;
            if (width <= 0) width = 10;
            if (height <= 0) height = 20;

            string[,] grid = new string[width, height];
            if (_previewLevel.InitialBoard != null)
            {
                foreach (var b in _previewLevel.InitialBoard)
                {
                    if (b.X >= 0 && b.X < width && b.Y >= 0 && b.Y < height)
                    {
                        grid[b.X, b.Y] = b.Type;
                    }
                }
            }

            GUILayout.BeginVertical(EditorStyles.helpBox);
            for (int y = height - 1; y >= 0; y--)
            {
                GUILayout.BeginHorizontal();
                for (int x = 0; x < width; x++)
                {
                    string type = grid[x, y];
                    string label = ".";
                    Color color = Color.white;

                    if (!string.IsNullOrEmpty(type))
                    {
                        label = type.Substring(0, 1);
                        color = type switch
                        {
                            "StarBlock" => Color.yellow,
                            "IceBlock" => Color.cyan,
                            "LockedBlock" => Color.red,
                            "KeyBlock" => Color.green,
                            "WoodBlock" => new Color(0.6f, 0.4f, 0.2f),
                            "StoneBlock" => Color.gray,
                            _ => Color.magenta
                        };
                    }

                    GUI.color = color;
                    GUILayout.Box(label, GUILayout.Width(20), GUILayout.Height(20));
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
            GUI.color = Color.white;
        }
    }
}
#endif
