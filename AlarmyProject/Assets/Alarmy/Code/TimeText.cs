namespace Alarmy
{
    // Formats universal time in the game's calendar (day and year lengths come from the game).
    public static class TimeText
    {
        // "1y, 78d, 01:08:39". A time already in the past gets a leading minus.
        public static string Remaining(double seconds)
        {
            Split(System.Math.Abs(seconds), out long years, out long days, out long hours, out long minutes, out long secs);
            string sign = seconds < 0 ? "-" : "";
            return $"{sign}{years}y, {days}d, {hours:00}:{minutes:00}:{secs:00}";
        }

        // "Year 13, Day 320 - 10h3m, 33s". Years and days start at 1.
        public static string Date(double universalTime)
        {
            Split(universalTime, out long years, out long days, out long hours, out long minutes, out long secs);
            return $"Year {years + 1}, Day {days + 1} - {hours}h{minutes}m, {secs}s";
        }

        public static void Split(double seconds, out long years, out long days, out long hours, out long minutes, out long secs)
        {
            var calendar = KSPUtil.dateTimeFormatter;
            long rest = (long)seconds;

            years = rest / (long)calendar.Year;
            rest %= (long)calendar.Year;
            days = rest / (long)calendar.Day;
            rest %= (long)calendar.Day;
            hours = rest / (long)calendar.Hour;
            rest %= (long)calendar.Hour;
            minutes = rest / (long)calendar.Minute;
            secs = rest % (long)calendar.Minute;
        }
    }
}
