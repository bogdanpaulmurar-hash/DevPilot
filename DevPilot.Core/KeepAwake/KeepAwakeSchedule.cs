using DevPilot.Models;

namespace DevPilot.Core.KeepAwake;

public static class KeepAwakeSchedule
{
    /// <summary>True when keep-awake should be active at <paramref name="now"/>.</summary>
    public static bool IsActive(KeepAwakeSettings s, DateTime now)
    {
        if (!s.Enabled) return false;
        if (!s.ScheduleEnabled) return true;
        return IsInside(s.ScheduleFrom, s.ScheduleTo, s.ScheduleDays, now);
    }

    /// <summary>True when <paramref name="now"/> is inside the daily window on one of the days (1 = Monday … 7 = Sunday).
    /// An unreadable time counts as "always".</summary>
    public static bool IsInside(string? fromText, string? toText, IReadOnlyCollection<int> days, DateTime now)
    {
        int day = now.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)now.DayOfWeek;
        if (!TryParse(fromText, out var from) || !TryParse(toText, out var to)) return true;
        var t = now.TimeOfDay;
        if (from <= to)
            return days.Contains(day) && t >= from && t < to;
        // Overnight window (e.g. 22:00 – 06:00): the part after midnight belongs to the previous day.
        if (t >= from) return days.Contains(day);
        int prev = day == 1 ? 7 : day - 1;
        return t < to && days.Contains(prev);
    }

    public static bool TryParse(string? text, out TimeSpan value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (TimeSpan.TryParse(text.Trim(), System.Globalization.CultureInfo.InvariantCulture, out value)
            && value >= TimeSpan.Zero && value < TimeSpan.FromDays(1))
            return true;
        return false;
    }
}
