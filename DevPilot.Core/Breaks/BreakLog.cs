using System.Text.Json;

namespace DevPilot.Core.Breaks;

public enum BreakOutcome { Completed, Skipped, Postponed, Deferred, Idle }

/// <summary>One line of the break log (no free text, only what happened and when).</summary>
public sealed record BreakLogEntry(DateTime At, string Rule, BreakOutcome Outcome, int Minutes);

/// <summary>Today's numbers for the page.</summary>
public sealed record BreakDaySummary(int Completed, int Skipped, int Postponed, int PostponedMinutes, int BreakMinutes);

/// <summary>Append-only JSON-lines log of breaks (local only), used for the skip allowance and the daily summary.</summary>
public sealed class BreakLog
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };
    private readonly string _path;
    private readonly object _gate = new();
    private readonly List<BreakLogEntry> _today = [];
    private DateOnly _day;

    public BreakLog(string path)
    {
        _path = path;
        LoadToday(DateTime.Now);
    }

    public string FilePath => _path;

    public void Add(BreakLogEntry entry)
    {
        lock (_gate)
        {
            if (DateOnly.FromDateTime(entry.At) != _day) LoadToday(entry.At);
            _today.Add(entry);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllText(_path, JsonSerializer.Serialize(entry, Json) + Environment.NewLine);
            }
            catch (IOException) { /* the log is a convenience; never break a break over it */ }
            catch (UnauthorizedAccessException) { }
        }
    }

    public int SkipsToday(DateTime now)
    {
        lock (_gate)
        {
            if (DateOnly.FromDateTime(now) != _day) LoadToday(now);
            return _today.Count(e => e.Outcome == BreakOutcome.Skipped);
        }
    }

    public BreakDaySummary Today(DateTime now)
    {
        lock (_gate)
        {
            if (DateOnly.FromDateTime(now) != _day) LoadToday(now);
            return Summarize(_today);
        }
    }

    public static BreakDaySummary Summarize(IEnumerable<BreakLogEntry> entries)
    {
        var list = entries.ToList();
        return new BreakDaySummary(
            list.Count(e => e.Outcome == BreakOutcome.Completed),
            list.Count(e => e.Outcome == BreakOutcome.Skipped),
            list.Count(e => e.Outcome == BreakOutcome.Postponed),
            list.Where(e => e.Outcome == BreakOutcome.Postponed).Sum(e => e.Minutes),
            list.Where(e => e.Outcome is BreakOutcome.Completed or BreakOutcome.Idle).Sum(e => e.Minutes));
    }

    private void LoadToday(DateTime now)
    {
        _day = DateOnly.FromDateTime(now);
        _today.Clear();
        try
        {
            if (!File.Exists(_path)) return;
            foreach (var line in File.ReadLines(_path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                BreakLogEntry? e;
                try { e = JsonSerializer.Deserialize<BreakLogEntry>(line, Json); }
                catch (JsonException) { continue; }
                if (e is not null && DateOnly.FromDateTime(e.At) == _day) _today.Add(e);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
