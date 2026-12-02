using System;

namespace LostAndFound.Infrastructure
{
    /// <summary>
    /// Campus time (Amman). AWS servers run in UTC, so DateTime.Now would be 3 hours off.
    /// </summary>
    public static class Clock
    {
        private static readonly TimeZoneInfo Amman = FindAmman();

        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Amman);

        public static DateTime Today => Now.Date;

        private static TimeZoneInfo FindAmman()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time"); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
            // Jordan has used UTC+3 all year since 2022.
            return TimeZoneInfo.CreateCustomTimeZone("Amman", TimeSpan.FromHours(3), "Amman", "Amman");
        }
    }
}
