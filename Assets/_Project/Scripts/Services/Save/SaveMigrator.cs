using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Services.Save
{
    /// <summary>
    /// Upgrades older save schemas to match the latest build definition structure.
    /// </summary>
    public class SaveMigrator
    {
        private readonly ITetribloxLogger _logger;
        public const int TargetVersion = 2; // Incremented for schema updates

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
            // Add future migration steps here: else if (from == 2 && to == 3) ...
        }
    }
}
