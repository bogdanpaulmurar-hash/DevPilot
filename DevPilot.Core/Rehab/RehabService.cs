using DevPilot.Core.Breaks;
using DevPilot.Models;

namespace DevPilot.Core.Rehab;

/// <summary>Entries wait in a local file until the sheet accepts them, so nothing is lost offline.</summary>
public sealed class RehabOutbox
{
    private readonly string _path;
    private readonly object _gate = new();
    private int _flushing;

    public RehabOutbox(string path) => _path = path;

    public void Add(string line)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllText(_path, line + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private List<string> Read()
    {
        try { return File.Exists(_path) ? File.ReadAllLines(_path).Where(l => !string.IsNullOrWhiteSpace(l)).ToList() : []; }
        catch (IOException) { return []; }
    }

    public int Count() { lock (_gate) return Read().Count; }

    /// <summary>Sends the waiting entries in order; stops at the first one that cannot be sent. Returns how many are left.</summary>
    public int Flush(IRehabGateway gateway)
    {
        if (!gateway.Configured || Interlocked.Exchange(ref _flushing, 1) == 1) return Count();
        try
        {
            List<string> snapshot;
            lock (_gate) snapshot = Read();
            int sent = 0;
            foreach (var line in snapshot)
            {
                var r = gateway.Post(line);
                // a row the sheet refuses would block the queue forever, so it is dropped like a sent one
                if (r is "ok" or "duplicate" || r.StartsWith("error", StringComparison.Ordinal)) sent++;
                else break;
            }
            lock (_gate)
            {
                var now = Read();
                try { File.WriteAllLines(_path, now.Skip(sent)); } catch (IOException) { }
                return Math.Max(0, now.Count - sent);
            }
        }
        finally { Interlocked.Exchange(ref _flushing, 0); }
    }
}

/// <summary>The rehab profile at work: reads the exercises, writes finished breaks.</summary>
public sealed class RehabService
{
    private readonly IRehabGateway _gateway;
    private readonly RehabOutbox _outbox;

    public RehabService(IRehabGateway gateway, string outboxPath)
    {
        _gateway = gateway;
        _outbox = new RehabOutbox(outboxPath);
    }

    public bool Configured => _gateway.Configured;
    public bool HasSecret => _gateway.HasSecret;
    public void SaveSecret(string secret) => _gateway.SaveSecret(secret);
    public int Waiting => _outbox.Count();

    /// <summary>Reads the exercise list (blocking; call from a background thread). Null when offline.</summary>
    public IReadOnlyList<RehabExercise>? Fetch()
    {
        var json = _gateway.Get("what=exercitii");
        return json is null ? null : RehabSheet.ParseExercises(json);
    }

    public int Flush() => _outbox.Flush(_gateway);

    /// <summary>Queues what a finished or skipped break means for the journal: one row per sheet exercise in it.</summary>
    public int LogOutcome(BreakSettings s, BreakRule rule, BreakOutcome outcome, DateTime at)
    {
        if (!s.Rehab.Enabled || outcome is not (BreakOutcome.Completed or BreakOutcome.Skipped)) return 0;
        var codes = rule.ExerciseIds.Where(i => i.StartsWith(RehabSheet.IdPrefix, StringComparison.Ordinal)).Select(i => i[RehabSheet.IdPrefix.Length..]).ToList();
        foreach (var code in codes)
        {
            _outbox.Add(outcome == BreakOutcome.Completed
                ? RehabSheet.EntryJson("exercitiu", code, "pauza pe laptop", s.Rehab.DeviceName, at)
                : RehabSheet.EntryJson("skip", code, "motiv: sarit pe laptop", s.Rehab.DeviceName, at));
        }
        return codes.Count;
    }
}
