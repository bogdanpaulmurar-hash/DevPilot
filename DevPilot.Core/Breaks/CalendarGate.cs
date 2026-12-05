using DevPilot.Models;

namespace DevPilot.Core.Breaks;

public enum CalendarBusy { Free, Tentative, Busy, OutOfOffice }

/// <summary>One calendar entry as the break logic needs it. No subject, location or attendees: those are never read.</summary>
public sealed record CalendarEvent(DateTime Start, DateTime End, CalendarBusy Busy, bool AllDay = false, bool Declined = false);

/// <summary>Decides whether a meeting is in the way of a break.</summary>
public static class CalendarGate
{
    public static bool Counts(CalendarEvent e, CalendarSettings s)
    {
        if (e.End <= e.Start) return false;
        if (e.Declined && !s.IncludeDeclined) return false;
        if (e.AllDay && !s.IncludeAllDay) return false;
        return e.Busy switch
        {
            CalendarBusy.Free => s.IncludeFree,
            CalendarBusy.Tentative => s.IncludeTentative,
            _ => true,
        };
    }

    /// <summary>
    /// The time the blocking meetings end, when one overlaps the span a break at <paramref name="start"/> would use
    /// (its length plus the buffer before the next meeting); null when the way is clear. Back-to-back meetings are chained.
    /// </summary>
    public static DateTime? BlockedUntil(IEnumerable<CalendarEvent> events, CalendarSettings s, DateTime start, TimeSpan length)
    {
        if (!s.Enabled) return null;
        var buffer = TimeSpan.FromMinutes(Math.Clamp(s.BufferBeforeMinutes, 0, 60));
        var list = events.Where(e => Counts(e, s)).OrderBy(e => e.Start).ToList();
        DateTime? until = null;
        var from = start;
        bool moved;
        do
        {
            moved = false;
            var to = from + length + buffer;
            foreach (var e in list)
            {
                if (e.End <= from || e.Start >= to) continue;
                if (until is null || e.End > until) { until = e.End; from = e.End; moved = true; }
            }
        } while (moved);
        return until;
    }
}
