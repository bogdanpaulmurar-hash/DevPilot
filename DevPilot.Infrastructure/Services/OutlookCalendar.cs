using System.Globalization;
using System.Runtime.InteropServices;
using DevPilot.Core.Breaks;
using DevPilot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DevPilot.Infrastructure.Services;

/// <summary>
/// Reads the busy times of classic Outlook through its COM interface (late bound, so DevPilot needs no Office files).
/// Only start, end, busy status and the all-day / declined flags are read; never subjects, places or people.
/// Outlook must already be running: DevPilot never starts it. The reading happens on its own thread every few minutes.
/// </summary>
public sealed class OutlookCalendar : ICalendarSource, IDisposable
{
    private const int OlFolderCalendar = 9;
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(3);

    [DllImport("ole32.dll")] private static extern int CLSIDFromProgID([MarshalAs(UnmanagedType.LPWStr)] string progId, out Guid clsid);
    [DllImport("oleaut32.dll")] private static extern int GetActiveObject(ref Guid clsid, IntPtr reserved, [MarshalAs(UnmanagedType.IUnknown)] out object? obj);

    private readonly ILogger<OutlookCalendar> _log;
    private readonly object _gate = new();
    private IReadOnlyList<CalendarEvent> _events = [];
    private string _status = "Off";
    private Thread? _thread;
    private CancellationTokenSource? _cts;

    public OutlookCalendar(ILogger<OutlookCalendar> log) => _log = log;

    public string Status { get { lock (_gate) return _status; } }

    public IReadOnlyList<CalendarEvent> Events(DateTime from, DateTime to)
    {
        lock (_gate) return _events.Where(e => e.End > from && e.Start < to).ToList();
    }

    public void SetEnabled(bool enabled)
    {
        if (enabled && _thread is null)
        {
            // One token per thread: a quick off/on can never leave two readers running.
            var cts = new CancellationTokenSource();
            _cts = cts;
            _thread = new Thread(() => Loop(cts.Token)) { IsBackground = true, Name = "DevPilot calendar" };
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
        }
        else if (!enabled && _thread is not null)
        {
            _cts?.Cancel();
            _cts = null;
            _thread = null;
            lock (_gate) { _events = []; _status = "Off"; }
        }
    }

    private void Loop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try { Read(token); }
            catch (Exception ex)
            {
                _log.LogDebug(ex, "Outlook calendar read failed");
                if (!token.IsCancellationRequested) Set([], "Outlook is not available");
            }
            if (token.WaitHandle.WaitOne(Every)) break;
        }
    }

    private void Read(CancellationToken token)
    {
        if (CLSIDFromProgID("Outlook.Application", out var clsid) != 0) { Set([], "Outlook is not installed"); return; }
        if (GetActiveObject(ref clsid, IntPtr.Zero, out var app) != 0 || app is null) { Set([], "Outlook is not running"); return; }
        object? ns = null, folder = null, items = null, found = null;
        try
        {
            dynamic a = app;
            ns = a.GetNamespace("MAPI");
            folder = ((dynamic)ns).GetDefaultFolder(OlFolderCalendar);
            items = ((dynamic)folder).Items;
            dynamic it = items;
            it.IncludeRecurrences = true;
            it.Sort("[Start]");
            var from = DateTime.Now.AddHours(-1);
            var to = DateTime.Now.AddDays(1);
            // Outlook filters use the US date format whatever the system language is.
            string f = from.ToString("g", CultureInfo.GetCultureInfo("en-US"));
            string t = to.ToString("g", CultureInfo.GetCultureInfo("en-US"));
            found = it.Restrict($"[Start] < '{t}' AND [End] > '{f}'");
            var list = new List<CalendarEvent>();
            int count = 0;
            foreach (dynamic item in (System.Collections.IEnumerable)found)
            {
                if (++count > 200) break;
                try
                {
                    DateTime start = item.Start, end = item.End;
                    int busy = item.BusyStatus;      // 0 free, 1 tentative, 2 busy, 3 out of office, 4 working elsewhere
                    bool allDay = item.AllDayEvent;
                    int response = item.ResponseStatus; // 4 = declined
                    list.Add(new CalendarEvent(start, end, busy switch { 0 or 4 => CalendarBusy.Free, 1 => CalendarBusy.Tentative, 3 => CalendarBusy.OutOfOffice, _ => CalendarBusy.Busy },
                        allDay, response == 4));
                }
                catch (Exception) { /* an item of another kind (meeting request, task): skip it */ }
                finally { if (item is not null && Marshal.IsComObject(item)) Marshal.ReleaseComObject(item); }
            }
            if (token.IsCancellationRequested) return;
            Set(list, list.Count == 1 ? "1 entry in the next 24 hours" : $"{list.Count} entries in the next 24 hours");
        }
        finally
        {
            foreach (var o in new[] { found, items, folder, ns, app })
                if (o is not null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o);
        }
    }

    private void Set(IReadOnlyList<CalendarEvent> events, string status)
    {
        lock (_gate) { _events = events; _status = status; }
    }

    public void Dispose() => _cts?.Cancel();
}
