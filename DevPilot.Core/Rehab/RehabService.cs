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
    private readonly string? _answeredPath;
    private readonly object _answeredGate = new();
    private readonly HashSet<string> _answered = [];

    public RehabService(IRehabGateway gateway, string outboxPath, string? answeredPath = null)
    {
        _gateway = gateway;
        _outbox = new RehabOutbox(outboxPath);
        _answeredPath = answeredPath;
        try { if (answeredPath is not null && File.Exists(answeredPath)) foreach (var l in File.ReadAllLines(answeredPath)) if (l.Length > 0) _answered.Add(l); }
        catch (IOException) { }
    }

    /// <summary>A check-in slot answered on this computer or seen answered on another device.</summary>
    public bool IsAnswered(string slot) { lock (_answeredGate) return _answered.Contains(slot); }

    public void MarkAnswered(string slot)
    {
        lock (_answeredGate)
        {
            if (!_answered.Add(slot) || _answeredPath is null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_answeredPath)!);
                File.WriteAllLines(_answeredPath, _answered.OrderBy(s => s, StringComparer.Ordinal).TakeLast(40));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>Slots answered on any device in the last days (blocking; null when offline).</summary>
    public IReadOnlyList<string>? FetchAnswered()
    {
        var json = _gateway.Get("what=slots&days=2");
        return json is null ? null : RehabSheet.ParseAnswered(json);
    }

    /// <summary>Queues a check-in for the journal and marks its slot answered here, so it does not come back.</summary>
    public void QueueCheckin(BreakSettings s, string slot, bool evening, CheckinAnswer a, DateTime at)
    {
        _outbox.Add(RehabSheet.EntryJson(evening ? RehabCheckins.Evening : RehabCheckins.Morning, a.Pain.ToString(), RehabSheet.CheckinComment(a, evening), s.Rehab.DeviceName, at, slot));
        // the same extra rows the phone app writes next to the check-in row
        foreach (var med in a.Medicines ?? [])
            _outbox.Add(RehabSheet.EntryJson("medicament", med, "luat la check-in", s.Rehab.DeviceName, at));
        if (a.PainZones is { Count: > 0 } zones)
            _outbox.Add(RehabSheet.EntryJson(RehabJournal.PainType, a.Pain.ToString(), RehabBody.PainSummary(zones) + "; la check-in", s.Rehab.DeviceName, at));
        if (a.Numbness is not null || a.NumbnessSide is not null || a.NumbnessZones is { Count: > 0 })
            _outbox.Add(RehabSheet.EntryJson("amorteala", a.Numbness?.ToString() ?? string.Empty, RehabBody.NumbnessSummary(a.NumbnessSide, a.Numbness, a.NumbnessZones) + "; la check-in", s.Rehab.DeviceName, at));
        if (evening && new string((a.Steps ?? string.Empty).Where(char.IsDigit).ToArray()) is { Length: > 0 } steps)
            _outbox.Add(RehabSheet.EntryJson("pasi", steps, "la check-in", s.Rehab.DeviceName, at));
        if (!evening && a.Place is "birou" or "munca_acasa" or "acasa" or "liber")
            _outbox.Add(RehabSheet.DayModeEntry(new DayMode(a.Place!, !DayMode.IsWorkPlace(a.Place) ? "fara" : (a.Notify ?? "telefon")), s.Rehab.DeviceName, at));
        if (evening && !string.IsNullOrWhiteSpace(a.SitDuration))
            _outbox.Add(RehabSheet.EntryJson("sedere", a.SitDuration!, "poz: " + (string.IsNullOrWhiteSpace(a.SitPosition) ? "nespecificat" : a.SitPosition) + "; aparitie: " + (string.IsNullOrWhiteSpace(a.SitOnset) ? "-" : a.SitOnset), s.Rehab.DeviceName, at));
        MarkAnswered(slot);
    }

    /// <summary>Today's choice of work place and break source from the journal (blocking; null when offline or not chosen yet).</summary>
    public DayMode? FetchDayMode(DateTime today)
    {
        var json = _gateway.Get("limit=80");
        return json is null ? null : DayMode.Parse(json, today);
    }

    /// <summary>The journal of the last days, newest first (blocking; null when offline or refused).</summary>
    public IReadOnlyList<RehabDay>? FetchDays(DateTime now, int days = 7)
    {
        var json = _gateway.Get("limit=400");
        return json is null ? null : RehabJournal.ParseDays(json, now, days);
    }

    /// <summary>Queues a pain note (0-10) for the journal, in the same form the phone app writes it.</summary>
    public void QueuePain(BreakSettings s, int score, DateTime at) =>
        _outbox.Add(RehabSheet.EntryJson(RehabJournal.PainType, Math.Clamp(score, 0, 10).ToString(), "nota rapida pe laptop", s.Rehab.DeviceName, at));

    /// <summary>The medicines to offer at this check-in (blocking; null when offline or the plan cannot be read).</summary>
    public IReadOnlyList<string>? FetchMedsForCheckin(bool evening, DateTime now)
    {
        var plan = _gateway.Get("what=meds");
        if (plan is null) return null;
        var meds = RehabMeds.Parse(plan);
        if (meds.Count == 0) return null;
        var rows = _gateway.Get("limit=80");
        var taken = rows is null ? new HashSet<string>() : RehabJournal.MedsTaken(rows, DateOnly.FromDateTime(now));
        return RehabMeds.ForCheckin(meds, evening, DateOnly.FromDateTime(now), taken);
    }

    /// <summary>Today's medicine doses and physio package with their state from the journal (blocking; null when offline).</summary>
    public IReadOnlyList<TodayItem>? FetchToday(DateTime now)
    {
        var ex = Fetch();
        if (ex is null) return null;
        var plan = _gateway.Get("what=meds");
        var meds = plan is null ? [] : RehabMeds.Parse(plan);
        return RehabToday.Build(ex, meds, _gateway.Get("limit=400"), DateOnly.FromDateTime(now));
    }

    /// <summary>Queues a package exercise as done, partly done or skipped, in the phone app's wording.</summary>
    public void QueueExercise(BreakSettings s, string code, TodayState state, DateTime at) =>
        _outbox.Add(state == TodayState.Skipped
            ? RehabSheet.EntryJson("skip", code, "motiv: nefacut", s.Rehab.DeviceName, at)
            : RehabSheet.EntryJson("exercitiu", code, state == TodayState.Partial ? "facut partial" : "bifat manual", s.Rehab.DeviceName, at));

    /// <summary>Queues a medicine dose as taken.</summary>
    public void QueueMedicine(BreakSettings s, string key, DateTime at) =>
        _outbox.Add(RehabSheet.EntryJson("medicament", key, "luat", s.Rehab.DeviceName, at));

    /// <summary>The summaries the sheet wrote (blocking; null when offline or refused).</summary>
    public IReadOnlyList<RehabSummary>? FetchSummaries()
    {
        var json = _gateway.Get("what=rezumat");
        return json is null ? null : RehabSummaries.Parse(json);
    }

    /// <summary>Asks for a summary now (online only; "ok", "duplicate", "offline" or "error: …").</summary>
    public string RequestSummary(BreakSettings s, bool weekly, DateTime at) =>
        _gateway.Post(RehabSummaries.RequestJson(weekly, s.Rehab.DeviceName, at));

    /// <summary>Adds an exercise of your own to the sheet (online only).</summary>
    public string AddExercise(string name, string how, IEnumerable<string> contexts) =>
        _gateway.Post(RehabSummaries.NewExerciseJson(name, how, contexts));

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
