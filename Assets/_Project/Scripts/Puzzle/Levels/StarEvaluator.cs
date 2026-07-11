using System;

namespace Tetriblox.Puzzle.Levels
{
    /// <summary>
    /// Computes player star rating (1 to 3 stars) based on level progression performance metrics.
    /// </summary>
    public static class StarEvaluator
    {
        /// <summary>
        /// Evaluates star rating for a completed level match.
        /// </summary>
        /// <param name="level">Level definition config.</param>
        /// <param name="score">Final score achieved.</param>
        /// <param name="placements">Total pieces locked onto the board.</param>
        /// <param name="timeSeconds">Total elapsed seconds.</param>
        /// <param name="undoCount">Number of times Undo booster was used.</param>
        /// <param name="hintCount">Number of times Hint booster was used.</param>
        /// <returns>Star rating integer between 1 and 3.</returns>
        public static int Evaluate(
            LevelDefinition level,
            int score,
            int placements,
            float timeSeconds,
            int undoCount,
            int hintCount)
        {
            // Default baseline for completing the stage
            int stars = 1;

            if (level == null) return stars;

            // Target thresholds for premium scores
            int star1Score = level.Metadata.Star1Threshold > 0 ? level.Metadata.Star1Threshold : 500;
            int star2Score = level.Metadata.Star2Threshold > 0 ? level.Metadata.Star2Threshold : 1000;
            int star3Score = level.Metadata.Star3Threshold > 0 ? level.Metadata.Star3Threshold : 1500;

            if (score >= star3Score)
            {
                return 3;
            }
            else if (score >= star2Score)
            {
                return 2;
            }
            else if (score >= star1Score)
            {
                return 1;
            }
            else
            {
                return 1; // Minimum 1 star for completing the level
            }
        }
    }
}
