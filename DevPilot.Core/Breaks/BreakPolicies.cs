using DevPilot.Models;

namespace DevPilot.Core.Breaks;

/// <summary>Emergency skip: hold the button; after the daily allowance the word "skip" has to be typed as well.</summary>
public static class SkipPolicy
{
    public const string ConfirmWord = "skip";

    public static bool NeedsTypedConfirmation(BreakSettings s, int skipsToday) => skipsToday >= s.SkipsPerDay;

    public static bool IsConfirmed(string? typed) =>
        string.Equals(typed?.Trim(), ConfirmWord, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Real idle time: input that DevPilot's own keep-awake injected (mouse nudge, F15) must not count as the user
/// being back, otherwise time away would never count as a break.
/// </summary>
public sealed class IdleFilter
{
    private uint _lastRealInput;
    private bool _known;

    /// <summary>Tolerance between a nudge and the input tick it produced.</summary>
    public const uint NudgeToleranceMs = 1000;

    /// <param name="nowTick">Environment.TickCount now (low 32 bits).</param>
    /// <param name="lastInputTick">GetLastInputInfo tick.</param>
    /// <param name="lastNudgeTick">Tick of the last input DevPilot injected (0 = never).</param>
    public TimeSpan Update(uint nowTick, uint lastInputTick, uint lastNudgeTick)
    {
        bool injected = lastNudgeTick != 0 && Diff(lastInputTick, lastNudgeTick) <= NudgeToleranceMs;
        if (!_known)
        {
            _lastRealInput = lastInputTick;
            _known = true;
        }
        else if (lastInputTick != _lastRealInput && !injected)
            _lastRealInput = lastInputTick;
        return TimeSpan.FromMilliseconds(unchecked(nowTick - _lastRealInput));
    }

    private static uint Diff(uint a, uint b) => a >= b ? a - b : b - a;
}

/// <summary>One app that has used the microphone or camera, as Windows records it.</summary>
public readonly record struct DeviceUse(string App, long LastUsedStart, long LastUsedStop);

/// <summary>Decides from Windows' microphone/camera usage records whether a call is going on.</summary>
public static class CallDetection
{
    /// <summary>An app is using the device when it started and has not stopped (stop time 0).</summary>
    public static bool IsInUse(DeviceUse u) => u.LastUsedStart > 0 && u.LastUsedStop == 0;

    public static IReadOnlyList<string> ActiveApps(IEnumerable<DeviceUse> uses, IReadOnlyCollection<string> ignored) =>
        uses.Where(IsInUse)
            .Where(u => !ignored.Any(i => i.Length > 0 && u.App.Contains(i, StringComparison.OrdinalIgnoreCase)))
            .Select(u => ShortName(u.App))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// Whether the full-screen / presentation probe may run. While a break is running its own full-screen overlay makes
    /// Windows report a "busy" full-screen state, which would read as a presentation and end the break within seconds.
    /// </summary>
    public static bool ProbePresenting(bool detectPresenting, BreakPhase phase) =>
        detectPresenting && phase != BreakPhase.Running;

    /// <summary>"C:#Program Files#App#app.exe" → "app"; "MSTeams_8wekyb3d8bbwe" → "MSTeams".</summary>
    public static string ShortName(string app)
    {
        var s = app.Replace('#', '\\');
        int slash = s.LastIndexOf('\\');
        if (slash >= 0) s = s[(slash + 1)..];
        if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s[..^4];
        int us = s.IndexOf('_');
        if (us > 0 && slash < 0) s = s[..us];
        return s;
    }
}

/// <summary>A monitor as the overlay sees it (pixels).</summary>
public sealed record ScreenInfo(string DeviceName, int Left, int Top, int Width, int Height, bool IsPrimary)
{
    public string Label(int index) => $"{index + 1}. {Width}×{Height}" + (IsPrimary ? " · main" : string.Empty);
}

public static class OverlayScreens
{
    /// <summary>Monitors that get the overlay: not excluded, and not showing a call app when that is asked.</summary>
    public static IReadOnlyList<ScreenInfo> Choose(IReadOnlyList<ScreenInfo> all, BreakSettings s, IReadOnlyCollection<string> monitorsWithCallApps)
    {
        return all.Where(m => !s.ExcludedMonitors.Contains(m.DeviceName, StringComparer.OrdinalIgnoreCase))
            .Where(m => !s.SkipMonitorsWithCallApps || !monitorsWithCallApps.Contains(m.DeviceName, StringComparer.OrdinalIgnoreCase))
            .ToList();
    }
}
