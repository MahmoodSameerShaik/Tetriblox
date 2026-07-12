using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    public enum DeviceTier
    {
        Low,
        Medium,
        High
    }

    /// <summary>
    /// Runtime device-tier classification from SystemInfo heuristics. <see cref="Classify"/> is a
    /// pure function over plain values (not SystemInfo directly), so it's unit-testable without a
    /// real device - only <see cref="DetectIfNeeded"/> touches SystemInfo.
    /// </summary>
    public static class DeviceProfile
    {
        public static DeviceTier CurrentTier { get; private set; } = DeviceTier.Medium;
        private static bool _detected;

        /// <summary>Classifies the current device once and caches the result. Side-effect-free
        /// beyond that cache, safe to call unconditionally at boot.</summary>
        public static void DetectIfNeeded()
        {
            if (_detected) return;
            _detected = true;
            CurrentTier = Classify(SystemInfo.systemMemorySize, SystemInfo.processorCount, SystemInfo.graphicsMemorySize);
        }

        /// <summary>Pure classification: given RAM (MB), logical processor count, and VRAM (MB),
        /// returns a device tier. Thresholds are deliberately coarse (typical budget/flagship
        /// Android splits circa the mid-2020s) since this drives visual-effect intensity, not
        /// anything gameplay-critical.</summary>
        public static DeviceTier Classify(int systemMemoryMb, int processorCount, int graphicsMemoryMb)
        {
            if (systemMemoryMb <= 3072 || processorCount <= 4 || graphicsMemoryMb <= 512)
            {
                return DeviceTier.Low;
            }
            if (systemMemoryMb >= 6144 && processorCount >= 8 && graphicsMemoryMb >= 2048)
            {
                return DeviceTier.High;
            }
            return DeviceTier.Medium;
        }

        /// <summary>Test-only: clears the cached detection so DetectIfNeeded() re-runs.</summary>
        public static void ResetForTests()
        {
            _detected = false;
            CurrentTier = DeviceTier.Medium;
        }
    }
}
