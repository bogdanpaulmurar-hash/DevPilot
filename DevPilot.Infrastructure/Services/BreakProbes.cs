using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using DevPilot.Core.Breaks;
using DevPilot.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace DevPilot.Infrastructure.Services;

/// <summary>
/// Calls are read from the per-user microphone/camera usage records Windows keeps for its privacy settings
/// (no admin rights, no audio access): an app whose last use has a start and no stop is using the device now.
/// </summary>
public sealed class BreakProbes : IBreakProbes
{
    private const string ConsentStore = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore";
    private static readonly string[] Devices = ["microphone", "webcam", "graphicsCaptureProgrammatic", "graphicsCaptureWithoutBorder"];

    private readonly IKeepAwakeService _keepAwake;
    private readonly ILogger<BreakProbes> _log;
    private readonly IdleFilter _idle = new();
    private bool _warned;

    public BreakProbes(IKeepAwakeService keepAwake, ILogger<BreakProbes> log)
    {
        _keepAwake = keepAwake;
        _log = log;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);

    [DllImport("user32.dll")]
    private static extern bool CloseDesktop(IntPtr desktop);

    private const uint DesktopSwitch = 0x0100;

    /// <summary>
    /// While the lock screen (or the sign-in screen) is shown, the input desktop cannot be opened by a normal process.
    /// </summary>
    public bool IsLocked
    {
        get
        {
            try
            {
                var h = OpenInputDesktop(0, false, DesktopSwitch);
                if (h == IntPtr.Zero) return true;
                CloseDesktop(h);
                return false;
            }
            catch (Exception ex)
            {
                if (!_lockWarned) { _lockWarned = true; _log.LogWarning(ex, "Lock detection unavailable"); }
                return false;
            }
        }
    }

    private bool _lockWarned;

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    /// <summary>
    /// QUNS_BUSY (2), QUNS_RUNNING_D3D_FULL_SCREEN (3) and QUNS_PRESENTATION_MODE (4): a slideshow, a full-screen app or
    /// presentation mode. Window screen sharing is covered by the capture entries of the usage records.
    /// </summary>
    public bool IsPresenting()
    {
        try { return SHQueryUserNotificationState(out int state) == 0 && state is 2 or 3 or 4; }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or COMException)
        {
            return false;
        }
    }

    public IReadOnlyList<string> ActiveCallApps(IReadOnlyCollection<string> ignored)
    {
        var uses = new List<DeviceUse>();
        try
        {
            foreach (var device in Devices)
            {
                using var root = Registry.CurrentUser.OpenSubKey($@"{ConsentStore}\{device}");
                if (root is null) continue;
                foreach (var name in root.GetSubKeyNames())
                {
                    using var key = root.OpenSubKey(name);
                    if (key is null) continue;
                    if (name.Equals("NonPackaged", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var app in key.GetSubKeyNames())
                        {
                            using var appKey = key.OpenSubKey(app);
                            if (appKey is not null) uses.Add(Read(app, appKey));
                        }
                    }
                    else uses.Add(Read(name, key));
                }
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            if (!_warned) _log.LogWarning(ex, "Could not read microphone/camera usage; calls are not detected");
            _warned = true;
        }
        return CallDetection.ActiveApps(uses, ignored);
    }

    private static DeviceUse Read(string app, RegistryKey key) =>
        new(app, ToLong(key.GetValue("LastUsedTimeStart")), ToLong(key.GetValue("LastUsedTimeStop")));

    private static long ToLong(object? v) => v switch { long l => l, int i => i, _ => 0 };

    public TimeSpan RealIdle() =>
        _idle.Update(unchecked((uint)Environment.TickCount), NativeInput.LastInputTick(), _keepAwake.LastNudgeTick);

    // ── Monitors ─────────────────────────────────────────────────────────
    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, IntPtr rect, IntPtr data);
    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc proc, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX info);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    private const uint MONITOR_DEFAULTTONULL = 0;
    private const uint MONITORINFOF_PRIMARY = 1;

    public IReadOnlyList<ScreenInfo> Screens()
    {
        var list = new List<ScreenInfo>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (h, _, _, _) =>
        {
            if (Info(h) is { } s) list.Add(s);
            return true;
        }, IntPtr.Zero);
        return list.OrderBy(s => s.Left).ThenBy(s => s.Top).ToList();
    }

    private static ScreenInfo? Info(IntPtr monitor)
    {
        var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
        if (!GetMonitorInfo(monitor, ref info)) return null;
        var r = info.rcMonitor;
        return new ScreenInfo(info.szDevice, r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top, (info.dwFlags & MONITORINFOF_PRIMARY) != 0);
    }

    public IReadOnlyCollection<string> MonitorsWithWindowsOf(IReadOnlyCollection<string> processNames)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (processNames.Count == 0) return result;
        var pids = new HashSet<uint>();
        foreach (var name in processNames)
        {
            Process[] procs;
            try { procs = Process.GetProcessesByName(name); }
            catch (InvalidOperationException) { continue; }
            foreach (var p in procs) { pids.Add((uint)p.Id); p.Dispose(); }
        }
        if (pids.Count == 0) return result;
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd) || IsIconic(hwnd) || GetWindowTextLength(hwnd) == 0) return true;
            GetWindowThreadProcessId(hwnd, out uint pid);
            if (!pids.Contains(pid)) return true;
            // Skip tiny helper windows.
            if (GetWindowRect(hwnd, out var r) && (r.Right - r.Left < 200 || r.Bottom - r.Top < 150)) return true;
            var mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONULL);
            if (mon != IntPtr.Zero && Info(mon) is { } s) result.Add(s.DeviceName);
            return true;
        }, IntPtr.Zero);
        return result;
    }
}
