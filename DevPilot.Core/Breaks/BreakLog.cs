using System.Text.Json;

namespace DevPilot.Core.Breaks;

/// <summary>Started and Interrupted are new in 2.27; a break counts as Completed only when it ran to its end.</summary>
public enum BreakOutcome { Completed, Skipped, Postponed, Deferred, Idle, Started, Interrupted }

/// <summary>One line of the break log (no free text, only what happened and when).</summary>
public sealed record BreakLogEntry(DateTime At, string Rule, BreakOutcome Outcome, int Minutes);

/// <summary>Today's numbers for the page.</summary>
public sealed record BreakDaySummary(int Completed, int Skipped, int Postponed, int PostponedMinutes, int BreakMinutes, int Interrupted = 0);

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

    /// <summary>Raised after an entry was added (on the caller's thread).</summary>
    public event EventHandler? Added;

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
        Added?.Invoke(this, EventArgs.Empty);
    }

    public int SkipsToday(DateTime now)
    {
        lock (_gate)
        {
            if (DateOnly.FromDateTime(now) != _day) LoadToday(now);
            return _today.Count(e => e.Outcome == BreakOutcome.Skipped);
        }
    }

    /// <summary>The entries of the last <paramref name="days"/> days (today included), oldest first.</summary>
    public IReadOnlyList<BreakLogEntry> Recent(DateTime now, int days)
    {
        var from = DateOnly.FromDateTime(now).AddDays(-(Math.Max(days, 1) - 1));
        var result = new List<BreakLogEntry>();
        lock (_gate)
        {
            try
            {
                if (!File.Exists(_path)) return result;
                foreach (var line in File.ReadLines(_path))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    BreakLogEntry? e;
                    try { e = JsonSerializer.Deserialize<BreakLogEntry>(line, Json); }
                    catch (JsonException) { continue; }
                    if (e is not null && DateOnly.FromDateTime(e.At) >= from) result.Add(e);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return result.OrderBy(e => e.At).ToList();
    }

    /// <summary>One readable line per entry, in the break language ("14:05  Exercise session — Interrupted after 3 min").</summary>
    public static string Describe(BreakLogEntry e, string? language)
    {
        string what = e.Outcome switch
        {
            BreakOutcome.Completed => BreakText.Get(language, "hCompleted"),
            BreakOutcome.Skipped => BreakText.Get(language, "hSkipped"),
            BreakOutcome.Postponed => BreakText.Get(language, "hPostponed", e.Minutes),
            BreakOutcome.Deferred => BreakText.Get(language, "hDeferred"),
            BreakOutcome.Idle => BreakText.Get(language, "hIdle"),
            BreakOutcome.Started => BreakText.Get(language, "hStarted"),
            _ => BreakText.Get(language, "hInterrupted", e.Minutes),
        };
        return $"{e.At:HH:mm}  {e.Rule} — {what}";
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
            list.Where(e => e.Outcome is BreakOutcome.Completed or BreakOutcome.Idle or BreakOutcome.Interrupted).Sum(e => e.Minutes),
            list.Count(e => e.Outcome == BreakOutcome.Interrupted));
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
