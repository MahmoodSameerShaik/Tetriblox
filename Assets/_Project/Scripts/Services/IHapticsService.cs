namespace Tetriblox.Services
{
    /// <summary>
    /// Governs haptic vibration feedback for mobile devices.
    /// </summary>
    public interface IHapticsService
    {
        /// <summary>
        /// Triggers a brief, low-amplitude vibration suitable for menu item selects.
        /// </summary>
        void VibrateLight();

        /// <summary>
        /// Triggers a medium vibration suitable for block movements and collisions.
        /// </summary>
        void VibrateMedium();

        /// <summary>
        /// Triggers a heavy, high-amplitude vibration suitable for line clears.
        /// </summary>
        void VibrateHeavy();

        /// <summary>
        /// Toggles haptic feedback active status.
        /// </summary>
        void SetEnabled(bool enabled);
    }
}
