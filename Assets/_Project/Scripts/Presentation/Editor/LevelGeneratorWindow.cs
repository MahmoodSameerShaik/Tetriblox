#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using Tetriblox.Gameplay.Board;
using Tetriblox.LevelValidation.Validation;
using Tetriblox.Puzzle.Levels;

namespace Tetriblox.Presentation.Editor
{
    /// <summary>
    /// Developer-only Unity Editor utility for level templating, editing, validation, and
    /// difficulty analysis. Saves are one-click and use a project-relative path.
    /// </summary>
    public class LevelGeneratorWindow : EditorWindow
    {
        // Mirrors Tetriblox.Puzzle.Obstacles.ObstacleRegistry's registered type names.
        // Kept as a flat list here since the registry doesn't expose enumeration, and pulling
        // it in would require widening that class's public surface for an editor-only convenience.
        private static readonly string[] KnownEntityTypes =
        {
            "", "SteelBlock", "IceBlock", "LockedBlock", "StarBlock", "BombBlock", "WoodBlock",
            "StoneBlock", "KeyBlock", "PortalTile", "ConveyorTile", "SwitchTile", "LaserTile",
            "CrateBlock", "TntBlock"
        };

        private static readonly string[] ObjectiveTypes =
        {
            "ClearLines", "DestroyObstacle", "CollectStars", "ClearBoard", "SurviveTurns", "ReachScore", "ActivateSwitches"
        };

        private static readonly string[] TriggerConditionTypes =
        {
            "TurnCount", "BlockDestroyed", "SwitchActivated", "ObjectiveCompleted", "CollectiblePicked", "BossHpChanged", "PieceLocked"
        };

        private static readonly string[] TriggerActionTypes =
        {
            "SpawnObstacle", "RemoveObstacle", "OpenGate", "ActivateLaser", "SpawnCollectible", "ChangeEnvironment", "PlayAnimation", "WinGame", "LoseGame"
        };

        private int _worldIndex = 1;
        private int _levelIndex = 1;
        private string _levelName = "New Level Stage";
        private string _difficultyTier = "Normal";
        private int _targetScore = 1500;
        private int _timeLimit = 0;
        private bool _allowBoosters = true;

        private string _statusMessage = "";
        private LevelDefinition? _editingLevel;
        private Vector2Int? _selectedCell;
        private Vector2 _scrollPos;

        [MenuItem("Tetriblox/Level Generator")]
        public static void ShowWindow()
        {
            GetWindow<LevelGeneratorWindow>("Level Generator");
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            GUILayout.Label("Tetriblox Level Content Generator", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            _worldIndex = EditorGUILayout.IntSlider("World Index", _worldIndex, 1, 20);
            _levelIndex = EditorGUILayout.IntSlider("Level Index", _levelIndex, 1, 99);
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
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("New Template")) GenerateTemplate();
            if (GUILayout.Button("Load Existing")) LoadExistingLevel();
            if (GUILayout.Button("Save")) SaveLevel();
            if (GUILayout.Button("Validate + Analyze")) ValidateAndAnalyze();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            if (!string.IsNullOrEmpty(_statusMessage))
            {
                EditorGUILayout.HelpBox(_statusMessage, MessageType.Info);
            }

            if (_editingLevel != null)
            {
                EditorGUILayout.Space();
                GUILayout.Label($"Editing: {_editingLevel.Id}", EditorStyles.boldLabel);
                DrawEditableBoardGrid();
                DrawCellInspector();
                DrawObjectivesEditor();
                DrawTriggersEditor();
            }

            EditorGUILayout.EndScrollView();
        }

        private string CurrentLevelId => $"level_{_worldIndex}_{_levelIndex:00}";
        private string CurrentWorldId => $"world_{_worldIndex}";

        /// <summary>
        /// Project-relative save path (works regardless of which machine/checkout the project
        /// lives in) - replaces the previous hardcoded absolute path.
        /// </summary>
        private string CurrentLevelFolder => Path.Combine(Application.dataPath, "Resources", "Levels", CurrentWorldId);
        private string CurrentLevelPath => Path.Combine(CurrentLevelFolder, $"{CurrentLevelId}.json");

        private void GenerateTemplate()
        {
            _editingLevel = new LevelDefinition
            {
                Id = CurrentLevelId,
                WorldId = CurrentWorldId,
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
                    new() { Type = "ClearLines", TargetValue = 15 }
                }
            };
            _selectedCell = null;
            _statusMessage = $"New template ready for {CurrentLevelId}. Click Save to write it to disk.";
        }

        private void LoadExistingLevel()
        {
            if (!File.Exists(CurrentLevelPath))
            {
                _statusMessage = $"Load failed: {CurrentLevelPath} does not exist.";
                _editingLevel = null;
                return;
            }

            try
            {
                string json = File.ReadAllText(CurrentLevelPath);
                _editingLevel = JsonUtility.FromJson<LevelDefinition>(json);
                _selectedCell = null;
                _statusMessage = $"Loaded {CurrentLevelId}.";
            }
            catch (Exception ex)
            {
                _statusMessage = $"Load failed: {ex.Message}";
                _editingLevel = null;
            }
        }

        private void SaveLevel()
        {
            if (_editingLevel == null)
            {
                _statusMessage = "Nothing to save - generate a template or load a level first.";
                return;
            }

            if (!Directory.Exists(CurrentLevelFolder))
            {
                Directory.CreateDirectory(CurrentLevelFolder);
            }

            string json = JsonUtility.ToJson(_editingLevel, true);
            File.WriteAllText(CurrentLevelPath, json);
            AssetDatabase.Refresh();
            _statusMessage = $"Saved to: {CurrentLevelPath}";
        }

        private void ValidateAndAnalyze()
        {
            if (_editingLevel == null)
            {
                _statusMessage = "Nothing to validate - generate a template or load a level first.";
                return;
            }

            string json = JsonUtility.ToJson(_editingLevel);
            ILevelValidator validator = new LevelValidator();
            bool isValid = validator.ValidateLevel(json, out string validationMessage);

            DifficultyReport report = DifficultyAnalyzer.Analyze(_editingLevel);
            BalancingRecommendation balance = LevelBalancer.Recommend(_editingLevel, report);

            string validationLine = isValid ? "VALID" : $"INVALID - {validationMessage}";
            _statusMessage =
                $"Validation: {validationLine}\n" +
                $"Difficulty: {report.DifficultyScore}/10 (density {report.BoardDensity:P0}, obstacles {report.ObstacleComplexity:P0}, tightness {report.PieceBudgetTightness:P0})\n" +
                $"Recommended stars: {balance.RecommendedStar1Threshold} / {balance.RecommendedStar2Threshold} / {balance.RecommendedStar3Threshold}\n" +
                $"Recommended placement limit: {balance.RecommendedPlacementLimit}" +
                (balance.RecommendedTimeLimitSeconds > 0 ? $", time limit: {balance.RecommendedTimeLimitSeconds}s" : "");
        }

        private void DrawEditableBoardGrid()
        {
            if (_editingLevel == null) return;

            int width = _editingLevel.BoardConfig.Width > 0 ? _editingLevel.BoardConfig.Width : 10;
            int height = _editingLevel.BoardConfig.Height > 0 ? _editingLevel.BoardConfig.Height : 20;

            var cellByPos = new Dictionary<(int, int), InitialBlockData>();
            foreach (var b in _editingLevel.InitialBoard)
            {
                cellByPos[(b.X, b.Y)] = b;
            }

            GUILayout.Label("Board (click a cell to edit it):", EditorStyles.miniBoldLabel);
            GUILayout.BeginVertical(EditorStyles.helpBox);
            for (int y = height - 1; y >= 0; y--)
            {
                GUILayout.BeginHorizontal();
                for (int x = 0; x < width; x++)
                {
                    cellByPos.TryGetValue((x, y), out var block);
                    string label = block != null ? block.Type.Substring(0, Math.Min(1, block.Type.Length)) : ".";
                    Color color = GetCellColor(block?.Type);

                    bool isSelected = _selectedCell.HasValue && _selectedCell.Value.x == x && _selectedCell.Value.y == y;
                    GUI.color = isSelected ? Color.white : color;
                    GUI.backgroundColor = isSelected ? Color.blue : Color.white;
                    if (GUILayout.Button(label, GUILayout.Width(20), GUILayout.Height(20)))
                    {
                        _selectedCell = new Vector2Int(x, y);
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
            GUI.color = Color.white;
            GUI.backgroundColor = Color.white;
        }

        private static Color GetCellColor(string? type)
        {
            if (string.IsNullOrEmpty(type)) return Color.white;
            return type switch
            {
                "StarBlock" => Color.yellow,
                "IceBlock" => Color.cyan,
                "LockedBlock" => Color.red,
                "KeyBlock" => Color.green,
                "WoodBlock" => new Color(0.6f, 0.4f, 0.2f),
                "StoneBlock" => Color.gray,
                "SteelBlock" => new Color(0.4f, 0.4f, 0.4f),
                "BombBlock" => new Color(1f, 0.3f, 0.3f),
                "PortalTile" => new Color(0.6f, 0.2f, 0.8f),
                "ConveyorTile" => new Color(0.9f, 0.6f, 0.1f),
                "SwitchTile" => new Color(0.1f, 0.7f, 0.7f),
                "LaserTile" => new Color(0.9f, 0.1f, 0.1f),
                "CrateBlock" => new Color(0.7f, 0.55f, 0.3f),
                "TntBlock" => new Color(0.9f, 0.25f, 0.1f),
                _ => Color.magenta
            };
        }

        private void DrawCellInspector()
        {
            if (_editingLevel == null || !_selectedCell.HasValue) return;
            int x = _selectedCell.Value.x;
            int y = _selectedCell.Value.y;

            InitialBlockData? block = _editingLevel.InitialBoard.Find(b => b.X == x && b.Y == y);

            EditorGUILayout.Space();
            GUILayout.Label($"Cell ({x}, {y})", EditorStyles.boldLabel);

            string currentType = block?.Type ?? "";
            int typeIdx = Array.IndexOf(KnownEntityTypes, currentType);
            if (typeIdx < 0) typeIdx = 0;
            int newTypeIdx = EditorGUILayout.Popup("Type (empty = clear)", typeIdx, KnownEntityTypes);
            string newType = KnownEntityTypes[newTypeIdx];

            if (string.IsNullOrEmpty(newType))
            {
                if (block != null)
                {
                    _editingLevel.InitialBoard.Remove(block);
                }
                return;
            }

            if (block == null)
            {
                block = new InitialBlockData { X = x, Y = y, Type = newType, Integrity = 1 };
                _editingLevel.InitialBoard.Add(block);
            }
            block.Type = newType;
            block.Integrity = EditorGUILayout.IntField("Integrity", block.Integrity);
            block.Direction = EditorGUILayout.TextField("Direction (Left/Right/Up/Down)", block.Direction);
            block.Speed = EditorGUILayout.IntField("Speed", block.Speed);
            block.Interval = EditorGUILayout.IntField("Interval", block.Interval);
            block.Group = EditorGUILayout.TextField("Group (portal/switch linking)", block.Group);
            block.Mode = EditorGUILayout.TextField("Mode (laser: Continuous/Pulse/Triggered)", block.Mode);
        }

        private void DrawObjectivesEditor()
        {
            if (_editingLevel == null) return;

            EditorGUILayout.Space();
            GUILayout.Label("Objectives", EditorStyles.boldLabel);

            ObjectiveConfig? toRemove = null;
            foreach (var obj in _editingLevel.Objectives)
            {
                EditorGUILayout.BeginHorizontal();
                int idx = Array.IndexOf(ObjectiveTypes, obj.Type);
                if (idx < 0) idx = 0;
                idx = EditorGUILayout.Popup(idx, ObjectiveTypes, GUILayout.Width(140));
                obj.Type = ObjectiveTypes[idx];
                obj.TargetValue = EditorGUILayout.IntField(obj.TargetValue, GUILayout.Width(50));
                obj.TargetItem = EditorGUILayout.TextField(obj.TargetItem, GUILayout.Width(120));
                if (GUILayout.Button("X", GUILayout.Width(24))) toRemove = obj;
                EditorGUILayout.EndHorizontal();
            }
            if (toRemove != null) _editingLevel.Objectives.Remove(toRemove);

            if (GUILayout.Button("+ Add Objective"))
            {
                _editingLevel.Objectives.Add(new ObjectiveConfig { Type = "ClearLines", TargetValue = 1 });
            }
        }

        private void DrawTriggersEditor()
        {
            if (_editingLevel == null) return;

            EditorGUILayout.Space();
            GUILayout.Label("Triggers", EditorStyles.boldLabel);

            LevelTriggerConfig? toRemove = null;
            foreach (var trigger in _editingLevel.Triggers)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                int condIdx = Array.IndexOf(TriggerConditionTypes, trigger.ConditionType);
                if (condIdx < 0) condIdx = 0;
                condIdx = EditorGUILayout.Popup("Condition", condIdx, TriggerConditionTypes);
                trigger.ConditionType = TriggerConditionTypes[condIdx];
                if (GUILayout.Button("X", GUILayout.Width(24))) toRemove = trigger;
                EditorGUILayout.EndHorizontal();

                trigger.ConditionVal = EditorGUILayout.IntField("Condition Value", trigger.ConditionVal);
                trigger.ConditionItem = EditorGUILayout.TextField("Condition Item", trigger.ConditionItem);
                trigger.SwitchX = EditorGUILayout.IntField("Switch X", trigger.SwitchX);
                trigger.SwitchY = EditorGUILayout.IntField("Switch Y", trigger.SwitchY);

                int actIdx = Array.IndexOf(TriggerActionTypes, trigger.ActionType);
                if (actIdx < 0) actIdx = 0;
                actIdx = EditorGUILayout.Popup("Action", actIdx, TriggerActionTypes);
                trigger.ActionType = TriggerActionTypes[actIdx];
                trigger.ActionX = EditorGUILayout.IntField("Action X", trigger.ActionX);
                trigger.ActionY = EditorGUILayout.IntField("Action Y", trigger.ActionY);
                trigger.ActionItem = EditorGUILayout.TextField("Action Item", trigger.ActionItem);
                trigger.ActionVal = EditorGUILayout.IntField("Action Value", trigger.ActionVal);
                EditorGUILayout.EndVertical();
            }
            if (toRemove != null) _editingLevel.Triggers.Remove(toRemove);

            if (GUILayout.Button("+ Add Trigger"))
            {
                _editingLevel.Triggers.Add(new LevelTriggerConfig { ConditionType = "PieceLocked", ActionType = "PlayAnimation" });
            }
        }
    }
}
#endif
