namespace Tetriblox.Gameplay.Random
{
    /// <summary>
    /// Service abstracting random number generation to support seeded, deterministic replays and solvers.
    /// </summary>
    public interface IRandomProvider
    {
        /// <summary>
        /// Resets the PRNG generator using a specific seed.
        /// </summary>
        void SetSeed(int seed);

        /// <summary>
        /// Generates a random integer value in range [min, max).
        /// </summary>
        int Next(int min, int max);

        /// <summary>
        /// Generates a random floating point value in range [0.0, 1.0].
        /// </summary>
        float NextFloat();
    }
}
