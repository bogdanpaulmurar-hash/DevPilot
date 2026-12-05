using DevPilot.Core.Breaks;

namespace DevPilot.Core.Interfaces;

/// <summary>Meetings of the user's calendar. Reading never blocks: the list is refreshed in the background.</summary>
public interface ICalendarSource
{
    /// <summary>Entries that overlap [from, to) as last read; empty when the calendar is off or unavailable.</summary>
    IReadOnlyList<CalendarEvent> Events(DateTime from, DateTime to);

    /// <summary>A short note about the last read ("Outlook is not running", "3 entries today"), for the page.</summary>
    string Status { get; }

    /// <summary>Starts or stops reading, following the setting.</summary>
    void SetEnabled(bool enabled);
}

/// <summary>Closes the listed apps for a break and opens them again afterwards.</summary>
public interface IAppPauser
{
    /// <summary>Closes the running apps from the list and remembers how to reopen them (also across a crash of DevPilot).</summary>
    IReadOnlyList<string> Close(IEnumerable<DevPilot.Models.PauseApp> apps);

    /// <summary>Opens what <see cref="Close"/> closed. Safe to call when nothing was closed.</summary>
    void Reopen();

    /// <summary>Reopens what a previous run closed and never reopened (called at start).</summary>
    void Recover();
}
