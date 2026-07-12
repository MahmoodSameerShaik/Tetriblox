namespace Tetriblox.Presentation.Diagnostics
{
    /// <summary>
    /// Running performance statistics, updated once per frame by PerformanceMonitor. Plain C#
    /// state (no MonoBehaviour, no UnityEngine dependency) so it's trivial to unit test.
    /// </summary>
    public class PerformanceStatistics
    {
        public int TotalFrames { get; private set; }
        public float AverageFrameTimeMs { get; private set; }
        public float PeakMemoryBytes { get; private set; }
        public float CurrentMemoryBytes { get; private set; }
        public float LastSceneLoadTimeSeconds { get; set; }
        public float AverageInputLatencyMs { get; private set; }

        private float _frameTimeSumMs;
        private float _inputLatencySumMs;
        private int _inputLatencySamples;

        /// <summary>Call once per frame with the frame's delta time and current process memory usage.</summary>
        public void RecordFrame(float frameTimeSeconds, long currentMemoryBytes)
        {
            TotalFrames++;
            _frameTimeSumMs += frameTimeSeconds * 1000f;
            AverageFrameTimeMs = _frameTimeSumMs / TotalFrames;

            CurrentMemoryBytes = currentMemoryBytes;
            if (currentMemoryBytes > PeakMemoryBytes) PeakMemoryBytes = currentMemoryBytes;
        }

        /// <summary>Call whenever an input's time-to-effect is measured (e.g. touch-down to first
        /// gameplay reaction), in seconds.</summary>
        public void RecordInputLatency(float latencySeconds)
        {
            _inputLatencySamples++;
            _inputLatencySumMs += latencySeconds * 1000f;
            AverageInputLatencyMs = _inputLatencySumMs / _inputLatencySamples;
        }

        public void Reset()
        {
            TotalFrames = 0;
            _frameTimeSumMs = 0f;
            AverageFrameTimeMs = 0f;
            PeakMemoryBytes = 0f;
            CurrentMemoryBytes = 0f;
            LastSceneLoadTimeSeconds = 0f;
            _inputLatencySumMs = 0f;
            _inputLatencySamples = 0;
            AverageInputLatencyMs = 0f;
        }
    }
}
