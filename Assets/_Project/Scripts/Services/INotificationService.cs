using System;

namespace Tetriblox.Services
{
    /// <summary>
    /// Schedules and manages push/local player notifications.
    /// </summary>
    public interface INotificationService
    {
        /// <summary>
        /// Registers a local notification banner to trigger after a delay.
        /// </summary>
        void ScheduleNotification(string id, string title, string body, DateTime triggerTime);

        /// <summary>
        /// Cancels a pending notification.
        /// </summary>
        void CancelNotification(string id);

        /// <summary>
        /// Toggles whether player notifications are enabled.
        /// </summary>
        void SetEnabled(bool enabled);
    }
}
