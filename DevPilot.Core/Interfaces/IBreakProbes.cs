using DevPilot.Core.Breaks;

namespace DevPilot.Core.Interfaces;

/// <summary>Windows facts the break reminders need: calls, real idle time and monitors.</summary>
public interface IBreakProbes
{
    /// <summary>Apps using the microphone or camera right now (short names), minus the ignored ones.</summary>
    IReadOnlyList<string> ActiveCallApps(IReadOnlyCollection<string> ignored);

    /// <summary>True while a full-screen app, presentation mode or a screen share is active.</summary>
    bool IsPresenting();

    /// <summary>Time since the last input of the user (input injected by keep-awake does not count).</summary>
    TimeSpan RealIdle();

    /// <summary>True while the Windows session is locked (or disconnected).</summary>
    bool IsLocked { get; }

    /// <summary>Monitors in pixels.</summary>
    IReadOnlyList<ScreenInfo> Screens();

    /// <summary>Device names of monitors where a visible window of one of these processes is.</summary>
    IReadOnlyCollection<string> MonitorsWithWindowsOf(IReadOnlyCollection<string> processNames);
}
