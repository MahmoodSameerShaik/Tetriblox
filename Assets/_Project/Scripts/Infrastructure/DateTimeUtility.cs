using System;

namespace Tetriblox.Infrastructure
{
    /// <summary>
    /// Shared date-comparison helpers for systems that rotate content on a calendar
    /// cadence (daily/weekly challenges). Deliberately independent of any single
    /// manager so new rotating-content systems don't each reimplement the same
    /// TryParse-and-compare logic.
    /// </summary>
    public static class DateTimeUtility
    {
        /// <summary>
        /// True if <paramref name="nowUtc"/> falls on a different calendar day (local time)
        /// than the ISO-8601 timestamp stored in <paramref name="lastIsoUtc"/>, or if
        /// <paramref name="lastIsoUtc"/> is empty/unparseable (treated as "never happened").
        /// </summary>
        public static bool IsNewCalendarDay(string lastIsoUtc, DateTime nowUtc)
        {
            if (string.IsNullOrEmpty(lastIsoUtc) || !DateTime.TryParse(lastIsoUtc, out var last))
            {
                return true;
            }

            return nowUtc.ToLocalTime().Date > last.ToLocalTime().Date;
        }

        /// <summary>
        /// Deterministic, dependency-free weekly bucket: increments exactly once every 7
        /// days and is stable across a whole calendar year without needing ISO-8601 week
        /// arithmetic (which risks scripting-runtime API availability differences).
        /// </summary>
        public static int GetWeekBucket(DateTime utcDate)
        {
            return utcDate.Year * 100 + (utcDate.DayOfYear - 1) / 7;
        }

        /// <summary>
        /// True if <paramref name="nowUtc"/> falls in a different week bucket (see
        /// <see cref="GetWeekBucket"/>) than the ISO-8601 timestamp stored in
        /// <paramref name="lastIsoUtc"/>, or if it's empty/unparseable.
        /// </summary>
        public static bool IsNewWeekBucket(string lastIsoUtc, DateTime nowUtc)
        {
            if (string.IsNullOrEmpty(lastIsoUtc) || !DateTime.TryParse(lastIsoUtc, out var last))
            {
                return true;
            }

            return GetWeekBucket(nowUtc.ToLocalTime()) > GetWeekBucket(last.ToLocalTime());
        }
    }
}
