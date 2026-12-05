using DevPilot.Core.KeepAwake;
using DevPilot.Models;

namespace DevPilot.Core.Breaks;

public enum BreakPhase
{
    /// <summary>Counting down to the next reminder.</summary>
    Waiting,
    /// <summary>The notice ("in 2 min: …") is shown.</summary>
    Notice,
    /// <summary>The break is on (overlay or card with countdown).</summary>
    Running,
    /// <summary>Due during a call: waits until the call ends.</summary>
    Deferred,
}

public enum BreakEventKind { Notice, NoticeClosed, Started, Ended, Deferred }

public enum BreakEndReason { Completed, Skipped, Call, Stopped, Idle }

public sealed record BreakEvent(BreakEventKind Kind, BreakRule Rule, DateTime At, BreakEndReason? Reason = null);

/// <summary>What the scheduler needs to know about the PC at each tick.</summary>
public readonly record struct BreakInputs(DateTime Now, TimeSpan Idle, bool InCall);

/// <summary>
/// Timing of the reminders, without any UI: one reminder at a time goes Waiting → Notice → Running → Waiting.
/// A longer break absorbs shorter reminders due close to it, a break ends shorter timers too, time away from the
/// keyboard counts as a break, and nothing is forced during a call (the reminder waits until the call ends).
/// </summary>
public sealed class BreakScheduler
{
    /// <summary>A shorter reminder due this close to a longer one is merged into it.</summary>
    public static readonly TimeSpan MergeWindow = TimeSpan.FromMinutes(5);

    private sealed class RuleState
    {
        public DateTime DueAt;
        public int PostponedMinutes;
    }

    private readonly Dictionary<string, RuleState> _state = [];
    private BreakSettings _settings;
    private bool _inside;
    private bool _wasInCall;
    private DateTime? _callEndedAt;

    public BreakScheduler(BreakSettings settings) => _settings = settings;

    /// <summary>The reminder in Notice, Running or Deferred; null while waiting.</summary>
    public BreakRule? Current { get; private set; }
    public BreakPhase Phase { get; private set; } = BreakPhase.Waiting;
    /// <summary>When the current reminder is (or was) due.</summary>
    public DateTime CurrentDueAt { get; private set; }
    /// <summary>When the running break ends.</summary>
    public DateTime EndsAt { get; private set; }
    public DateTime StartedAt { get; private set; }
    /// <summary>True when the current break was started by hand ("Take a break now").</summary>
    public bool StartedByUser { get; private set; }
    public bool InCall { get; private set; }
    /// <summary>True while reminders are counted (enabled, inside working hours, not paused).</summary>
    public bool IsCounting => _inside;

    public void UpdateSettings(BreakSettings settings) => _settings = settings;

    public static bool IsWorkTime(BreakSettings s, DateTime now) =>
        s.Enabled && (s.PausedUntil is not { } p || now >= p) && KeepAwakeSchedule.IsInside(s.WorkFrom, s.WorkTo, s.WorkDays, now);

    /// <summary>When a rule is next due (null when it is not counted).</summary>
    public DateTime? DueAt(string ruleId) => _state.TryGetValue(ruleId, out var st) ? st.DueAt : null;

    public int PostponedMinutes(string ruleId) => _state.TryGetValue(ruleId, out var st) ? st.PostponedMinutes : 0;

    /// <summary>The next reminder that will come (the current one first).</summary>
    public (BreakRule Rule, DateTime DueAt)? Next()
    {
        if (Current is not null) return (Current, CurrentDueAt);
        var best = ActiveRules().Where(r => _state.ContainsKey(r.Id)).OrderBy(r => _state[r.Id].DueAt).FirstOrDefault();
        return best is null ? null : (best, _state[best.Id].DueAt);
    }

    public IReadOnlyList<BreakEvent> Tick(BreakInputs input)
    {
        var events = new List<BreakEvent>();
        var now = input.Now;
        var s = _settings;
        InCall = input.InCall;
        if (_wasInCall && !input.InCall) _callEndedAt = now;
        _wasInCall = input.InCall;

        bool inside = IsWorkTime(s, now);
        if (!inside)
        {
            // A running break may finish; a notice or a waiting reminder is dropped until work time again.
            if (Current is not null && Phase == BreakPhase.Running && s.Enabled && now < EndsAt)
            {
                _inside = false;
                return events;
            }
            if (Current is not null) Close(events, now, BreakEndReason.Stopped);
            _state.Clear();
            _inside = false;
            return events;
        }
        if (!_inside)
        {
            _state.Clear();
            _inside = true;
        }
        Sync(now);

        // Running: ends on time, or gives way to a call.
        if (Current is not null && Phase == BreakPhase.Running)
        {
            if (now >= EndsAt)
            {
                var rule = Current;
                Finish(now, rule, BreakEndReason.Completed);
                events.Add(new BreakEvent(BreakEventKind.Ended, rule, now, BreakEndReason.Completed));
            }
            else if (input.InCall)
            {
                var rule = Current;
                events.Add(new BreakEvent(BreakEventKind.Ended, rule, now, BreakEndReason.Call));
                Phase = BreakPhase.Deferred;
                events.Add(new BreakEvent(BreakEventKind.Deferred, rule, now));
            }
            return events;
        }

        // Away from the keyboard long enough = the break was taken.
        if (s.IdleCountsAsBreak && input.Idle > TimeSpan.Zero)
        {
            foreach (var r in ActiveRules())
            {
                if (input.Idle < Duration(r)) continue;
                if (Current?.Id == r.Id)
                {
                    events.Add(new BreakEvent(Phase == BreakPhase.Notice ? BreakEventKind.NoticeClosed : BreakEventKind.Ended, r, now, BreakEndReason.Idle));
                    Current = null;
                    Phase = BreakPhase.Waiting;
                }
                Reset(r, now);
            }
        }

        // Deferred by a call: comes back as a new notice a little after the call.
        if (Current is not null && Phase == BreakPhase.Deferred)
        {
            if (input.InCall) return events;
            var after = (_callEndedAt ?? now) + TimeSpan.FromMinutes(Math.Clamp(s.AfterCallMinutes, 0, 30));
            var st = _state[Current.Id];
            st.DueAt = Max(after, now + Notice(s));
            CurrentDueAt = st.DueAt;
            Phase = BreakPhase.Notice;
            events.Add(new BreakEvent(BreakEventKind.Notice, Current, now));
            return events;
        }

        if (Current is not null && Phase == BreakPhase.Notice)
        {
            CurrentDueAt = _state[Current.Id].DueAt;
            if (now < CurrentDueAt) return events;
            if (input.InCall)
            {
                Phase = BreakPhase.Deferred;
                events.Add(new BreakEvent(BreakEventKind.Deferred, Current, now));
                return events;
            }
            Start(now, Current, byUser: false);
            events.Add(new BreakEvent(BreakEventKind.Started, Current, now));
            return events;
        }

        // Waiting: pick the reminder whose notice time has come.
        var notice = Notice(s);
        var due = ActiveRules().Where(r => now >= _state[r.Id].DueAt - notice).OrderBy(r => _state[r.Id].DueAt).FirstOrDefault();
        if (due is null) return events;
        // A longer reminder due soon takes its place (the break includes the change of position).
        var longer = ActiveRules()
            .Where(r => Duration(r) > Duration(due) && _state[r.Id].DueAt <= _state[due.Id].DueAt + MergeWindow)
            .OrderByDescending(Duration).FirstOrDefault();
        if (longer is not null)
        {
            _state[longer.Id].DueAt = Min(_state[longer.Id].DueAt, _state[due.Id].DueAt);
            due = longer;
        }
        Current = due;
        CurrentDueAt = Max(_state[due.Id].DueAt, now);
        _state[due.Id].DueAt = CurrentDueAt;
        if (Notice(s) == TimeSpan.Zero)
        {
            if (input.InCall)
            {
                Phase = BreakPhase.Deferred;
                events.Add(new BreakEvent(BreakEventKind.Deferred, due, now));
                return events;
            }
            if (now < CurrentDueAt) { Current = null; return events; }
            Start(now, due, byUser: false);
            events.Add(new BreakEvent(BreakEventKind.Started, due, now));
            return events;
        }
        // The notice is shown during a call too (with postpone); the break itself waits for the call to end.
        Phase = BreakPhase.Notice;
        var minNotice = TimeSpan.FromSeconds(30);
        if (CurrentDueAt < now + minNotice) CurrentDueAt = _state[due.Id].DueAt = now + minNotice;
        events.Add(new BreakEvent(BreakEventKind.Notice, due, now));
        return events;
    }

    /// <summary>Postpone choices for the current reminder: all of them during a call, else those within the cap.</summary>
    public IReadOnlyList<int> PostponeChoices()
    {
        if (Current is null || Phase is not (BreakPhase.Notice or BreakPhase.Deferred)) return [];
        if (InCall || Phase == BreakPhase.Deferred) return _settings.PostponeOptions;
        int used = PostponedMinutes(Current.Id);
        return _settings.PostponeOptions.Where(m => used + m <= _settings.PostponeCapMinutes).ToList();
    }

    /// <summary>Minutes still allowed to postpone the current reminder (outside calls).</summary>
    public int PostponeLeft() => Current is null ? 0 : Math.Max(0, _settings.PostponeCapMinutes - PostponedMinutes(Current.Id));

    public bool Postpone(int minutes, DateTime now)
    {
        if (Current is null || minutes <= 0 || !PostponeChoices().Contains(minutes)) return false;
        var st = _state[Current.Id];
        st.DueAt = Max(st.DueAt, now) + TimeSpan.FromMinutes(minutes);
        // Postponing during a call does not use up the cap.
        if (!InCall && Phase != BreakPhase.Deferred) st.PostponedMinutes += minutes;
        Current = null;
        Phase = BreakPhase.Waiting;
        return true;
    }

    /// <summary>"Start now" on the notice, or "Take a break now" for a rule (from the page or the tray).</summary>
    public bool StartNow(DateTime now, BreakRule? rule = null)
    {
        if (Phase == BreakPhase.Running) return false;
        rule ??= Current;
        if (rule is null) return false;
        if (!_state.ContainsKey(rule.Id)) _state[rule.Id] = new RuleState { DueAt = now };
        bool byUser = Current?.Id != rule.Id || Phase == BreakPhase.Notice;
        Current = rule;
        CurrentDueAt = now;
        Start(now, rule, byUser);
        return true;
    }

    /// <summary>Ends the running break early (emergency skip). It comes back after the retry time.</summary>
    public BreakRule? Skip(DateTime now)
    {
        if (Current is null || Phase != BreakPhase.Running) return null;
        var rule = Current;
        Current = null;
        Phase = BreakPhase.Waiting;
        if (_state.TryGetValue(rule.Id, out var st))
        {
            st.DueAt = now + TimeSpan.FromMinutes(Math.Clamp(Math.Min(_settings.SkipRetryMinutes, rule.EveryMinutes), 1, 480));
            st.PostponedMinutes = 0;
        }
        return rule;
    }

    /// <summary>"Done" on a running break: counts as taken (for short reminders shown as a card).</summary>
    public BreakRule? Complete(DateTime now)
    {
        if (Current is null || Phase != BreakPhase.Running) return null;
        var rule = Current;
        Finish(now, rule, BreakEndReason.Completed);
        return rule;
    }

    /// <summary>Drops the current reminder and restarts every timer (after the settings changed a lot, or on resume).</summary>
    public void ResetAll(DateTime now)
    {
        Current = null;
        Phase = BreakPhase.Waiting;
        _state.Clear();
        _inside = false;
    }

    private IEnumerable<BreakRule> ActiveRules() => _settings.Rules.Where(r => r.Enabled);

    private void Sync(DateTime now)
    {
        var active = ActiveRules().ToList();
        var ids = active.Select(r => r.Id).ToHashSet();
        foreach (var id in _state.Keys.Where(k => !ids.Contains(k)).ToList()) _state.Remove(id);
        foreach (var r in active)
        {
            var max = now + Every(r);
            if (!_state.TryGetValue(r.Id, out var st)) _state[r.Id] = new RuleState { DueAt = max };
            else if (st.DueAt > max) st.DueAt = max; // the interval was shortened
        }
        if (Current is not null && !ids.Contains(Current.Id))
        {
            Current = null;
            Phase = BreakPhase.Waiting;
        }
        else if (Current is not null && active.FirstOrDefault(r => r.Id == Current.Id) is { } fresh)
            Current = fresh;
    }

    private void Start(DateTime now, BreakRule rule, bool byUser)
    {
        Phase = BreakPhase.Running;
        StartedAt = now;
        StartedByUser = byUser;
        EndsAt = now + Duration(rule);
    }

    private void Finish(DateTime now, BreakRule rule, BreakEndReason reason)
    {
        Current = null;
        Phase = BreakPhase.Waiting;
        // A break also counts for every reminder that is not longer than it.
        foreach (var r in ActiveRules().Where(r => r.Id == rule.Id || Duration(r) <= Duration(rule)))
            Reset(r, now);
    }

    private void Close(List<BreakEvent> events, DateTime now, BreakEndReason reason)
    {
        if (Current is null) return;
        var kind = Phase == BreakPhase.Notice ? BreakEventKind.NoticeClosed : BreakEventKind.Ended;
        events.Add(new BreakEvent(kind, Current, now, reason));
        Current = null;
        Phase = BreakPhase.Waiting;
    }

    private void Reset(BreakRule r, DateTime now)
    {
        if (!_state.TryGetValue(r.Id, out var st)) _state[r.Id] = st = new RuleState();
        st.DueAt = now + Every(r);
        st.PostponedMinutes = 0;
    }

    /// <summary>Values are clamped here too: the page edits the settings live, before they are normalised.</summary>
    public static TimeSpan Every(BreakRule r) => TimeSpan.FromMinutes(Math.Clamp(r.EveryMinutes, 5, 480));
    public static TimeSpan Duration(BreakRule r) => TimeSpan.FromMinutes(Math.Clamp(r.DurationMinutes, 1, 60));
    public static TimeSpan Notice(BreakSettings s) => TimeSpan.FromMinutes(Math.Clamp(s.NoticeMinutes, 0, 30));

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
}
