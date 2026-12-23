using System;
using System.Globalization;

namespace Bhabhi.Core.Logging
{
    /// <summary>
    /// Resolves Indian Standard Time regardless of host timezone/device labels
    /// (docs/logging.md field spec: "timezone explicitly IST (+05:30) … never trust device zone
    /// labels in messages"). Tries the Windows zone id first, then the IANA id, then falls back to a
    /// fixed +05:30 custom zone so headless CI never throws on odd ICU sets.
    /// All formatting uses InvariantCulture for deterministic digits/separators in log lines.
    /// </summary>
    public static class IstClock
    {
        private const string DateFormatPattern = "yyyy-MM-dd";
        private const string TimeFormatPattern = "HH:mm:ss.fff";
        private static readonly Lazy<TimeZoneInfo> Zone = new Lazy<TimeZoneInfo>(ResolveZone);

        internal static TimeZoneInfo ZoneInfo => Zone.Value;

        public static TimeZoneInfo ResolveZone()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time"); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
            try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
            // Last-resort fallback: fixed-offset UTC+05:30 with no DST rules attached.
            return TimeZoneInfo.CreateCustomTimeZone(
                "IST Fixed (+05:30)", TimeSpan.FromHours(5.5),
                "(UTC+05:30) India Standard Time", "(UTC+05:30) India Standard Time");
        }

        private static DateTimeOffset ConvertUtcNowToIst() =>
            TimeZoneInfo.ConvertTime(new DateTimeOffset(DateTime.UtcNow, TimeSpan.Zero), Zone.Value);

        /// <summary>Date portion of a log line ("yyyy-MM-dd"), always IST wall-clock.</summary>
        public static string FormatDateInIst() =>
            ConvertUtcNowToIst().ToString(DateFormatPattern, CultureInfo.InvariantCulture);

        /// <summary>Time portion of a log line ("HH:mm:ss.SSS"), always IST wall-clock, milliseconds zero-padded.</summary>
        public static string FormatTimeInIst() =>
            ConvertUtcNowToIst().ToString(TimeFormatPattern, CultureInfo.InvariantCulture);

        /// <summary>Full timestamp prefix "[yyyy-MM-dd] [HH:mm:ss.SSS IST]" — two bracket groups exactly as logging.md examples show.</summary>
        public static string FormatTimestampBracketed() =>
            "[" + FormatDateInIst() + "] [" + FormatTimeInIst() + " IST]";
    }
}