using System.Diagnostics;
using System.Text.Json;
using DevPilot.Core.Interfaces;
using DevPilot.Models;
using Microsoft.Extensions.Logging;

namespace DevPilot.Infrastructure.Services;

/// <summary>
/// Closes chosen apps (for example Teams) for a break and opens them again afterwards. The apps are asked to close
/// politely first; one that stays alive (chat apps keep running in the tray) is stopped after a short wait.
/// What was closed is written to a small file so that a crash of DevPilot still brings the apps back at the next start.
/// </summary>
public sealed class AppPauser : IAppPauser
{
    private sealed record Closed(string Name, string Start);

    private readonly string _file;
    private readonly ILogger<AppPauser> _log;
    private readonly object _gate = new();

    public AppPauser(ILogger<AppPauser> log)
    {
        _log = log;
        _file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DevPilot", "breaks-closed.json");
    }

    public IReadOnlyList<string> Close(IEnumerable<PauseApp> apps)
    {
        var closed = new List<Closed>();
        lock (_gate)
        {
            foreach (var app in apps.Where(a => a.Enabled && !string.IsNullOrWhiteSpace(a.ProcessName)))
            {
                try
                {
                    var running = Process.GetProcessesByName(app.ProcessName);
                    if (running.Length == 0) continue;
                    string start = !string.IsNullOrWhiteSpace(app.Restart) ? app.Restart : ExePath(running);
                    foreach (var p in running) { try { p.CloseMainWindow(); } catch (Exception) { } }
                    var deadline = DateTime.UtcNow.AddSeconds(4);
                    while (DateTime.UtcNow < deadline && running.Any(p => !Exited(p))) Thread.Sleep(200);
                    foreach (var p in running.Where(p => !Exited(p))) { try { p.Kill(true); } catch (Exception) { } }
                    if (start.Length > 0) closed.Add(new Closed(app.ProcessName, start));
                    _log.LogInformation("Closed {App} for the break", app.ProcessName);
                }
                catch (Exception ex) { _log.LogWarning(ex, "Could not close {App}", app.ProcessName); }
            }
            Save(closed);
        }
        return closed.Select(c => c.Name).ToList();
    }

    public void Reopen()
    {
        lock (_gate)
        {
            foreach (var c in Load())
            {
                try
                {
                    if (Process.GetProcessesByName(c.Name).Length > 0) continue;
                    Process.Start(new ProcessStartInfo(c.Start) { UseShellExecute = true });
                    _log.LogInformation("Reopened {App} after the break", c.Name);
                }
                catch (Exception ex) { _log.LogWarning(ex, "Could not reopen {App}", c.Name); }
            }
            Save([]);
        }
    }

    public void Recover() => Reopen();

    private static bool Exited(Process p) { try { return p.HasExited; } catch (Exception) { return true; } }

    private static string ExePath(Process[] running)
    {
        foreach (var p in running)
        {
            try { if (p.MainModule?.FileName is { Length: > 0 } f) return f; }
            catch (Exception) { }
        }
        return string.Empty;
    }

    private List<Closed> Load()
    {
        try { return File.Exists(_file) ? JsonSerializer.Deserialize<List<Closed>>(File.ReadAllText(_file)) ?? [] : []; }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return []; }
    }

    private void Save(List<Closed> list)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            if (list.Count == 0) { if (File.Exists(_file)) File.Delete(_file); }
            else File.WriteAllText(_file, JsonSerializer.Serialize(list));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
