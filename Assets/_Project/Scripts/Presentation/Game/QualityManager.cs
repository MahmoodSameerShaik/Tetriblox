using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    public enum QualityPreset
    {
        Low,
        Medium,
        High,
        Ultra
    }

    /// <summary>
    /// Quality presets, runtime-switchable. Orchestrates the existing Sprint 12
    /// accessibility/performance gates (UIAnimation.ReducedMotion, ParticleManager.ReducedParticles)
    /// rather than building a second parallel effects-throttling system.
    ///
    /// Deliberately NOT auto-applied at boot: those same gates are also driven directly by the
    /// player's explicit Settings toggles (PlayerSettings.ReducedMotion/ReducedParticles), and
    /// PlayerSettings has no tri-state "unset" concept - unconditionally applying a device-tier
    /// guess at startup would silently overwrite a player's own accessibility choice every launch.
    /// Call Apply() explicitly (e.g. from a future quality-settings UI or the admin panel) instead.
    /// </summary>
    public static class QualityManager
    {
        public static QualityPreset CurrentPreset { get; private set; } = QualityPreset.High;

        /// <summary>Maps the current DeviceProfile tier to a starting preset - callers decide
        /// whether/when it's appropriate to call this (e.g. only for a save with no prior explicit
        /// quality choice recorded).</summary>
        public static QualityPreset SuggestPresetForCurrentDevice()
        {
            DeviceProfile.DetectIfNeeded();
            return DeviceProfile.CurrentTier switch
            {
                DeviceTier.Low => QualityPreset.Low,
                DeviceTier.High => QualityPreset.Ultra,
                _ => QualityPreset.Medium
            };
        }

        /// <summary>Applies a quality preset: sets the shared accessibility/perf gates and the
        /// Unity QualitySettings level. Real, observable effect - not a stub.</summary>
        public static void Apply(QualityPreset preset)
        {
            CurrentPreset = preset;

            bool reducedMotion;
            bool reducedParticles;
            int qualityLevelIndex;
            int maxLevel = Mathf.Max(0, QualitySettings.names.Length - 1);

            switch (preset)
            {
                case QualityPreset.Low:
                    reducedMotion = true;
                    reducedParticles = true;
                    qualityLevelIndex = 0;
                    break;
                case QualityPreset.Medium:
                    reducedMotion = false;
                    reducedParticles = true;
                    qualityLevelIndex = Mathf.Min(1, maxLevel);
                    break;
                case QualityPreset.High:
                    reducedMotion = false;
                    reducedParticles = false;
                    qualityLevelIndex = Mathf.Min(2, maxLevel);
                    break;
                case QualityPreset.Ultra:
                default:
                    reducedMotion = false;
                    reducedParticles = false;
                    qualityLevelIndex = maxLevel;
                    break;
            }

            Tetriblox.Presentation.Animations.UIAnimation.ReducedMotion = reducedMotion;
            ParticleManager.ReducedParticles = reducedParticles;
            QualitySettings.SetQualityLevel(qualityLevelIndex, applyExpensiveChanges: true);
        }
    }
}
