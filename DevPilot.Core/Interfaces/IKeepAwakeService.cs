using DevPilot.Models;

namespace DevPilot.Core.Interfaces;

public interface IKeepAwakeService : IDisposable
{
    /// <summary>True while a power request is held (enabled and inside the schedule).</summary>
    bool IsActive { get; }
    string StatusText { get; }
    /// <summary>Tick (Environment.TickCount) of the last input the keep-awake injected; 0 = none. Lets the break
    /// reminders tell a nudge from the user coming back.</summary>
    uint LastNudgeTick { get; }
    event EventHandler? StateChanged;
    void Apply(KeepAwakeSettings settings);
}
