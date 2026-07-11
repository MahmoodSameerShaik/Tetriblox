using Tetriblox.Puzzle.Levels;

namespace Tetriblox.LevelValidation.Validation
{
    /// <summary>
    /// Recommended balancing values for a level, derived from its <see cref="DifficultyReport"/>.
    /// </summary>
    public class BalancingRecommendation
    {
        public int RecommendedPlacementLimit;
        public int RecommendedTimeLimitSeconds;
        public int RecommendedStar1Threshold;
        public int RecommendedStar2Threshold;
        public int RecommendedStar3Threshold;
    }

    /// <summary>
    /// Recommends level balancing knobs (placement/time limits, star thresholds) from a
    /// difficulty score, so content authors have a starting point instead of guessing.
    /// Note: this lives in Tetriblox.LevelValidation rather than Tetriblox.Puzzle because it
    /// depends on DifficultyAnalyzer, and Puzzle does not (and should not) reference
    /// LevelValidation - the dependency only flows the other way in this codebase.
    /// </summary>
    public static class LevelBalancer
    {
        public static BalancingRecommendation Recommend(LevelDefinition level)
        {
            DifficultyReport report = DifficultyAnalyzer.Analyze(level);
            return Recommend(level, report);
        }

        public static BalancingRecommendation Recommend(LevelDefinition level, DifficultyReport report)
        {
            // Harder levels get a slightly more generous piece budget and time allowance so
            // difficulty comes from layout complexity rather than an artificially tight budget.
            const int basePlacements = 40;
            int placementBonus = report.DifficultyScore * 4;

            // Only recommend a time limit for levels that already opt into one (TimeLimit > 0);
            // most levels default to untimed and this shouldn't push authors toward adding limits.
            const int baseTimeSeconds = 30;
            int timeBonus = report.DifficultyScore * 10;

            return new BalancingRecommendation
            {
                RecommendedPlacementLimit = basePlacements + placementBonus,
                RecommendedTimeLimitSeconds = level.TimeLimit > 0 ? baseTimeSeconds + timeBonus : 0,
                RecommendedStar1Threshold = report.RecommendedStar1Threshold,
                RecommendedStar2Threshold = report.RecommendedStar2Threshold,
                RecommendedStar3Threshold = report.RecommendedStar3Threshold
            };
        }
    }
}
