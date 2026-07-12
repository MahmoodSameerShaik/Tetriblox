using System;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Services.Save
{
    /// <summary>
    /// Upgrades older save schemas to match the latest build definition structure.
    /// </summary>
    public class SaveMigrator
    {
        private readonly ITetribloxLogger _logger;
        public const int TargetVersion = 6; // Incremented for schema updates

        public SaveMigrator(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Examines save data version and applies sequential upgrade changes.
        /// </summary>
        /// <param name="data">The parsed player save data to inspect and modify.</param>
        /// <returns>True if migrations were applied successfully, false otherwise.</returns>
        public bool Migrate(PlayerSaveData data)
        {
            if (data.Version >= TargetVersion)
            {
                return false;
            }

            _logger.Log(LogSeverity.Info, $"Migrating save data from Version {data.Version} to {TargetVersion}", "MIGRATION");

            while (data.Version < TargetVersion)
            {
                int nextVersion = data.Version + 1;
                ApplyMigrationStep(data, data.Version, nextVersion);
                data.Version = nextVersion;
            }

            _logger.Log(LogSeverity.Info, $"Save migration completed. Current Version: {data.Version}", "MIGRATION");
            return true;
        }

        private void ApplyMigrationStep(PlayerSaveData data, int from, int to)
        {
            _logger.Log(LogSeverity.Verbose, $"Applying Migration: Version {from} -> {to}", "MIGRATION");

            if (from == 1 && to == 2)
            {
                // Version 2 addition example: Ensure inventory keys isn't zero if it was uninitialized
                if (data.Inventory.Keys < 5)
                {
                    data.Inventory.Keys = 5;
                }
            }
            else if (from == 2 && to == 3)
            {
                // Version 3 addition: Sprint 11 daily/weekly challenges + expanded statistics.
                // JsonUtility already defaults missing fields safely (Challenges is never null,
                // FastestLevelCompletionSeconds defaults to -1 meaning "unset"), but ensure a
                // fresh challenge rotation is triggered on next load rather than reusing a
                // pre-Sprint-11 empty date string in an unexpected way.
                data.Challenges ??= new PlayerChallengeState();
                data.Challenges.LastDailyChallengeDate = string.Empty;
                data.Challenges.LastWeeklyChallengeDate = string.Empty;
            }
            else if (from == 3 && to == 4)
            {
                // Version 4 addition: Sprint 12 accessibility settings. All new PlayerSettings
                // fields already default safely via JsonUtility's missing-field handling
                // (ColorBlindMode = "None", the rest = false) - nothing to transform.
            }
            else if (from == 4 && to == 5)
            {
                // Version 5 addition: Sprint 13 player accounts/leaderboards/purchase tracking.
                // Give every existing save (which predates accounts entirely) a stable anonymous
                // PlayerId immediately, rather than leaving it empty until the next sign-in call -
                // LocalAuthenticationService.SignInAnonymously treats a non-empty PlayerId as
                // "already signed in" and won't overwrite it.
                data.Account ??= new PlayerAccount();
                if (string.IsNullOrEmpty(data.Account.PlayerId))
                {
                    data.Account.PlayerId = Guid.NewGuid().ToString("N");
                    data.Account.IsAnonymous = true;
                }
                data.LeaderboardBests ??= new System.Collections.Generic.List<LeaderboardPersonalBest>();
                data.ProcessedPurchaseIds ??= new System.Collections.Generic.List<string>();
            }
            else if (from == 5 && to == 6)
            {
                // Version 6 addition: Sprint 15 first-time tutorial gate. Retroactively mark
                // existing players (anyone with real progress already) as having already seen it -
                // only a genuinely brand-new save should ever show the tutorial; showing it to a
                // veteran player migrating from an earlier version would be a jarring regression.
                bool hasExistingProgress = data.Progress.MaxUnlockedLevel > 1 || data.Progress.CompletedLevels.Count > 0;
                data.Progress.HasSeenTutorial = hasExistingProgress;
            }
            // Add future migration steps here: else if (from == 6 && to == 7) ...
        }
    }
}
