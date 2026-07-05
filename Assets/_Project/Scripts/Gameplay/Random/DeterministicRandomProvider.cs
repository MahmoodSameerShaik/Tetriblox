using System;

namespace Tetriblox.Gameplay.Random
{
    /// <summary>
    /// Seeded PRNG implementation of IRandomProvider based on System.Random.
    /// Ensures identical random streams on identical seeds.
    /// </summary>
    public class DeterministicRandomProvider : IRandomProvider
    {
        private System.Random _random;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeterministicRandomProvider"/> class.
        /// Defaults to an arbitrary seed.
        /// </summary>
        public DeterministicRandomProvider()
        {
            _random = new System.Random();
        }

        /// <inheritdoc />
        public void SetSeed(int seed)
        {
            _random = new System.Random(seed);
        }

        /// <inheritdoc />
        public int Next(int min, int max)
        {
            return _random.Next(min, max);
        }

        /// <inheritdoc />
        public float NextFloat()
        {
            return (float)_random.NextDouble();
        }
    }
}
