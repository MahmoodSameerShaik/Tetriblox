using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Puzzle.Levels;

namespace Tetriblox.LevelValidation.Validation
{
    /// <summary>
    /// Design-time difficulty report for a single level, computed purely from its JSON
    /// definition (no simulation). Complements <see cref="Puzzle.Levels.StarEvaluator"/>,
    /// which scores a completed run at runtime instead.
    /// </summary>
    public class DifficultyReport
    {
        public float BoardDensity;
        public float ObstacleComplexity;
        public float PieceBudgetTightness;

        /// <summary>Combined 1-10 difficulty estimate.</summary>
        public int DifficultyScore;

        public int RecommendedStar1Threshold;
        public int RecommendedStar2Threshold;
        public int RecommendedStar3Threshold;
    }

    /// <summary>
    /// Estimates level difficulty from its data alone, for content-authoring feedback.
    /// </summary>
    public static class DifficultyAnalyzer
    {
        // Higher weight = more difficulty contributed per instance of this obstacle type.
        private static readonly Dictionary<string, float> ObstacleWeights = new()
        {
            ["SteelBlock"] = 5f,
            ["TntBlock"] = 4f,
            ["LaserTile"] = 4f,
            ["StoneBlock"] = 3f,
            ["IceBlock"] = 2f,
            ["LockedBlock"] = 2f,
            ["PortalTile"] = 2f,
            ["ConveyorTile"] = 2f,
            ["SwitchTile"] = 1f,
            ["CrateBlock"] = 1f,
            ["WoodBlock"] = 1f,
            ["BombBlock"] = 1f,
            ["StarBlock"] = 0f,
            ["KeyBlock"] = 0f,
        };

        public static DifficultyReport Analyze(LevelDefinition level)
        {
            var report = new DifficultyReport();

            int width = level.BoardConfig.Width > 0 ? level.BoardConfig.Width : 10;
            int height = level.BoardConfig.Height > 0 ? level.BoardConfig.Height : 20;
            int totalCells = width * height;

            // 1. Board density
            int occupiedCells = level.InitialBoard?.Count ?? 0;
            report.BoardDensity = totalCells > 0 ? (float)occupiedCells / totalCells : 0f;

            // 2. Obstacle complexity - average weight per occupied cell (unweighted plain
            // blocks and unrecognized types contribute 0), scaled to a comparable 0-1 range.
            float weightSum = 0f;
            if (level.InitialBoard != null)
            {
                foreach (var block in level.InitialBoard)
                {
                    if (!string.IsNullOrEmpty(block.Type) && ObstacleWeights.TryGetValue(block.Type, out float w))
                    {
                        weightSum += w;
                    }
                }
            }
            report.ObstacleComplexity = occupiedCells > 0 ? Clamp01(weightSum / occupiedCells / 5f) : 0f;

            // 3. Piece-budget tightness - how close the hardest objective's target is to what's
            // achievable given the piece budget (sequence length, or PlacementLimit as a proxy
            // when using the endless randomizer). Reuses LevelValidator's rough ClearLines
            // estimate, generalized: assume ~4 cells cleared worth of progress per piece.
            int pieceBudget = level.PieceSequence != null && level.PieceSequence.Count > 0
                ? level.PieceSequence.Count
                : (level.PlacementLimit > 0 ? level.PlacementLimit : 0);

            float tightness = 0f;
            if (pieceBudget > 0 && level.Objectives != null)
            {
                foreach (var obj in level.Objectives)
                {
                    if (obj.Type != "ClearLines" || width <= 0) continue;
                    float maxAchievable = (pieceBudget * 4f) / width;
                    if (maxAchievable <= 0f) continue;
                    float ratio = obj.TargetValue / maxAchievable;
                    if (ratio > tightness) tightness = ratio;
                }
            }
            report.PieceBudgetTightness = Clamp01(tightness);

            // Combined score: density and obstacle complexity dominate (level layout is the
            // primary difficulty driver), piece-budget tightness is a smaller modifier.
            float combined = report.BoardDensity * 0.4f + report.ObstacleComplexity * 0.4f + report.PieceBudgetTightness * 0.2f;
            report.DifficultyScore = System.Math.Clamp((int)System.Math.Round(combined * 10f), 1, 10);

            // Recommended thresholds follow the same 50%/100%/150%-of-target convention already
            // used by LevelGeneratorWindow's template generator, kept consistent rather than
            // introducing a second formula.
            int targetScore = level.Metadata?.TargetScore > 0 ? level.Metadata.TargetScore : 1000;
            report.RecommendedStar1Threshold = Mathf.RoundToInt(targetScore * 0.5f);
            report.RecommendedStar2Threshold = targetScore;
            report.RecommendedStar3Threshold = Mathf.RoundToInt(targetScore * 1.5f);

            return report;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);
    }
}
