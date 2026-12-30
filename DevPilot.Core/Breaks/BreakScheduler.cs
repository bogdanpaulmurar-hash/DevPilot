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
    /// <summary>Due during a call or meeting: waits until it ends.</summary>
    Deferred,
}

public enum BreakEventKind { Notice, NoticeClosed, Started, Ended, Deferred }

public enum BreakEndReason { Completed, Skipped, Call, Stopped, Idle }

public sealed record BreakEvent(BreakEventKind Kind, BreakRule Rule, DateTime At, BreakEndReason? Reason = null);

/// <summary>What the scheduler needs to know about the PC at each tick.</summary>
public readonly record struct BreakInputs(DateTime Now, TimeSpan Idle, bool InCall, bool Locked = false);

/// <summary>
/// Timing of the reminders, without any UI: one reminder at a time goes Waiting → Notice → Running → Waiting.
/// A longer break absorbs shorter reminders due close to it, a break ends shorter timers too, time away from the
/// keyboard counts as a break, and nothing is forced during a call or a meeting (the reminder waits until it ends).
/// Timers start again when a quiet period or the end of a pause is over, and when an interval is edited.
/// </summary>
public sealed class BreakScheduler
{
    private sealed class RuleState
    {
        public DateTime DueAt;
        /// <summary>When the timer last started (the interval is counted from here).</summary>
        public DateTime Anchor;
        /// <summary>The interval DueAt was computed with (minutes).</summary>
        public int Every;
        public int PostponedMinutes;
        /// <summary>Set by a postpone; a postponed reminder is not merged back into a shorter one that is due.</summary>
        public bool Postponed;
        public int? PendingEvery;
        public DateTime PendingSince;
    }

    /// <summary>An edited interval is applied after it stayed the same this long (typing "25" passes through "2").</summary>
    public static readonly TimeSpan EditSettle = TimeSpan.FromSeconds(5);

    private readonly Dictionary<string, RuleState> _state = [];
    private BreakSettings _settings;
    private bool _inside;
    private bool _wasBlocked;
    private DateTime? _blockEndedAt;
    private DateTime? _lockedSince;

    public BreakScheduler(BreakSettings settings) => _settings = settings;

    /// <summary>
    /// Asks whether a meeting is in the way of a break that would start at the first argument and last the second:
    /// returns when the meeting(s) end, or null when the way is free. Set by the owner of the calendar.
    /// </summary>
    public Func<DateTime, TimeSpan, DateTime?>? CalendarBlock { get; set; }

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
    /// <summary>A microphone or camera is in use.</summary>
    public bool InCall { get; private set; }
    /// <summary>A meeting from the calendar is in the way until this time.</summary>
    public DateTime? CalendarBlockedUntil { get; private set; }
    public bool Blocked => InCall || CalendarBlockedUntil is not null;
    /// <summary>True while reminders are counted (enabled, inside working hours, not paused or quiet).</summary>
    public bool IsCounting => _inside;

    public void UpdateSettings(BreakSettings settings) => _settings = settings;

    public static bool IsWorkTime(BreakSettings s, DateTime now) =>
        s.Enabled && (s.PausedUntil is not { } p || now >= p)
        && KeepAwakeSchedule.IsInside(s.WorkFrom, s.WorkTo, s.WorkDays, now) && !InQuietPeriod(s, now);

    /// <summary>The quiet period that covers <paramref name="now"/>, if any (periods with a time that cannot be read never count).</summary>
    public static QuietPeriod? QuietAt(BreakSettings s, DateTime now)
    {
        foreach (var q in s.QuietPeriods ?? [])
        {
            if (!q.Enabled || q.Days is not { Count: > 0 }) continue;
            if (!KeepAwakeSchedule.TryParse(q.From, out _) || !KeepAwakeSchedule.TryParse(q.To, out _)) continue;
            if (KeepAwakeSchedule.IsInside(q.From, q.To, q.Days, now)) return q;
        }
        return null;
    }

    public static bool InQuietPeriod(BreakSettings s, DateTime now) => QuietAt(s, now) is not null;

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

        bool inside = IsWorkTime(s, now);
        if (!inside)
        {
            CalendarBlockedUntil = null;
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
            // Work time begins (or a quiet period or a pause ended): every timer starts again from here.
            _state.Clear();
            _inside = true;
        }
        Sync(now);

        // Screen locked: every reminder waits. A lock as long as a break counts as that break; a shorter one only delays the timers.
        if (input.Locked)
        {
            _lockedSince ??= now;
            if (Current is not null) Close(events, now, BreakEndReason.Stopped);
            return events;
        }
        if (_lockedSince is { } lockedAt)
        {
            _lockedSince = null;
            var away = now - lockedAt;
            foreach (var r in ActiveRules())
            {
                if (s.IdleCountsAsBreak && away >= Dur(r)) { Reset(r, now); continue; }
                if (!_state.TryGetValue(r.Id, out var st)) continue;
                st.DueAt += away;
                st.Anchor += away;
            }
        }

        // Calendar: is a meeting in the way of the break that is current (or would start now)?
        TimeSpan span = Current is null ? TimeSpan.Zero : Phase == BreakPhase.Running ? EndsAt - now : Dur(Current);
        CalendarBlockedUntil = CalendarBlock?.Invoke(now, span);
        bool blocked = input.InCall || CalendarBlockedUntil is not null;
        if (_wasBlocked && !blocked) _blockEndedAt = now;
        _wasBlocked = blocked;

        // Running: ends on time, or gives way to a call or a meeting.
        if (Current is not null && Phase == BreakPhase.Running)
        {
            if (now >= EndsAt)
            {
                var rule = Current;
                Finish(now, rule);
                events.Add(new BreakEvent(BreakEventKind.Ended, rule, now, BreakEndReason.Completed));
            }
            else if (blocked)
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
                if (input.Idle < Dur(r)) continue;
                if (Current?.Id == r.Id)
                {
                    events.Add(new BreakEvent(Phase == BreakPhase.Notice ? BreakEventKind.NoticeClosed : BreakEventKind.Ended, r, now, BreakEndReason.Idle));
                    Current = null;
                    Phase = BreakPhase.Waiting;
                }
                Reset(r, now);
            }
        }

        // Deferred by a call or meeting: comes back as a new notice a little after it ended.
        if (Current is not null && Phase == BreakPhase.Deferred)
        {
            if (blocked) return events;
            var after = (_blockEndedAt ?? now) + TimeSpan.FromMinutes(Math.Clamp(s.AfterCallMinutes, 0, 30));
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
            // A call or meeting that starts while the notice counts down: the notice goes away and the reminder waits silently.
            if (blocked && s.QuietWhileBlocked)
            {
                Phase = BreakPhase.Deferred;
                events.Add(new BreakEvent(BreakEventKind.Deferred, Current, now));
                return events;
            }
            if (now < CurrentDueAt) return events;
            if (blocked)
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
        var window = TimeSpan.FromMinutes(Math.Clamp(s.MergeMinutes, 0, 30));
        var longer = ActiveRules()
            .Where(r => Dur(r) > Dur(due) && !_state[r.Id].Postponed && _state[r.Id].DueAt <= _state[due.Id].DueAt + window)
            .OrderByDescending(Dur).FirstOrDefault();
        if (longer is not null)
        {
            _state[longer.Id].DueAt = Min(_state[longer.Id].DueAt, _state[due.Id].DueAt);
            due = longer;
        }
        Current = due;
        CurrentDueAt = Max(_state[due.Id].DueAt, now);
        _state[due.Id].DueAt = CurrentDueAt;
        if (notice == TimeSpan.Zero)
        {
            if (blocked)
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
        // Quiet mode: nothing is shown during a call or meeting; the reminder waits and comes back as a notice afterwards.
        if (blocked && s.QuietWhileBlocked)
        {
            Phase = BreakPhase.Deferred;
            events.Add(new BreakEvent(BreakEventKind.Deferred, due, now));
            return events;
        }
        // Otherwise the notice is shown during a call or meeting too (with postpone); the break itself waits for it to end.
        Phase = BreakPhase.Notice;
        var minNotice = TimeSpan.FromSeconds(30);
        if (CurrentDueAt < now + minNotice) CurrentDueAt = _state[due.Id].DueAt = now + minNotice;
        events.Add(new BreakEvent(BreakEventKind.Notice, due, now));
        return events;
    }

    /// <summary>Postpone choices for the current reminder: all of them while blocked, else those within the cap.</summary>
    public IReadOnlyList<int> PostponeChoices()
    {
        if (Current is null || Phase is not (BreakPhase.Notice or BreakPhase.Deferred)) return [];
        if (Blocked || Phase == BreakPhase.Deferred) return _settings.PostponeOptions;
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
        st.Postponed = true;
        // Postponing during a call or meeting does not use up the cap.
        if (!Blocked && Phase != BreakPhase.Deferred) st.PostponedMinutes += minutes;
        Current = null;
        Phase = BreakPhase.Waiting;
        return true;
    }

    /// <summary>"Start now" on the notice, or "Take a break now" for a rule (from the page or the tray).</summary>
    /// <summary>Puts a reminder into its notice phase as if it were due in <paramref name="dueIn"/> (for the test button).</summary>
    public bool ForceNotice(BreakRule rule, DateTime now, TimeSpan dueIn)
    {
        if (Current is not null || !_inside) return false;
        if (!_state.TryGetValue(rule.Id, out var st)) _state[rule.Id] = st = NewState(rule, now);
        st.DueAt = now + dueIn;
        Current = rule;
        CurrentDueAt = st.DueAt;
        Phase = BreakPhase.Notice;
        StartedByUser = false;
        return true;
    }

    public bool StartNow(DateTime now, BreakRule? rule = null)
    {
        if (Phase == BreakPhase.Running) return false;
        rule ??= Current;
        if (rule is null) return false;
        if (!_state.ContainsKey(rule.Id)) _state[rule.Id] = NewState(rule, now);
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
        Finish(now, rule);
        return rule;
    }

    /// <summary>Drops the current reminder and starts every timer again from the next tick ("start the program from now").</summary>
    public void ResetAll(DateTime now)
    {
        Current = null;
        Phase = BreakPhase.Waiting;
        _state.Clear();
        _inside = false;
    }

    private IEnumerable<BreakRule> ActiveRules() => _settings.Rules.Where(r => r.Enabled);

    /// <summary>While a test run is on (test button), the break lasts this long instead of the reminder's duration.</summary>
    public TimeSpan? TestDuration { get; set; }

    private TimeSpan Dur(BreakRule r) => TestDuration is { } d && Current?.Id == r.Id ? d : BreakPlan.DurationOf(r, _settings.Exercises);

    private static int EveryMinutes(BreakRule r) => Math.Clamp(r.EveryMinutes, 5, 480);

    private static RuleState NewState(BreakRule r, DateTime now) =>
        new() { Anchor = now, Every = EveryMinutes(r), DueAt = now + TimeSpan.FromMinutes(EveryMinutes(r)) };

    private void Sync(DateTime now)
    {
        var active = ActiveRules().ToList();
        var ids = active.Select(r => r.Id).ToHashSet();
        foreach (var id in _state.Keys.Where(k => !ids.Contains(k)).ToList()) _state.Remove(id);
        foreach (var r in active)
        {
            int every = EveryMinutes(r);
            if (!_state.TryGetValue(r.Id, out var st)) { _state[r.Id] = NewState(r, now); continue; }
            if (st.Every == every) { st.PendingEvery = null; continue; }
            // The interval was edited: re-plan from the anchor once the new value is stable.
            if (st.PendingEvery != every) { st.PendingEvery = every; st.PendingSince = now; continue; }
            if (now - st.PendingSince < EditSettle) continue;
            st.Every = every;
            st.PendingEvery = null;
            st.DueAt = Max(st.Anchor + TimeSpan.FromMinutes(every), now + Notice(_settings) + TimeSpan.FromMinutes(1));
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
        EndsAt = now + Dur(rule);
    }

    private void Finish(DateTime now, BreakRule rule)
    {
        Current = null;
        Phase = BreakPhase.Waiting;
        // A break also counts for every reminder that is not longer than it.
        foreach (var r in ActiveRules().Where(r => r.Id == rule.Id || Dur(r) <= Dur(rule)))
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

    private void Reset(BreakRule r, DateTime now) => _state[r.Id] = NewState(r, now);

    /// <summary>Values are clamped here too: the page edits the settings live, before they are normalised.</summary>
    public static TimeSpan Every(BreakRule r) => TimeSpan.FromMinutes(EveryMinutes(r));
    public static TimeSpan Duration(BreakRule r) => TimeSpan.FromMinutes(Math.Clamp(r.DurationMinutes, 1, 60));
    public static TimeSpan Notice(BreakSettings s) => TimeSpan.FromMinutes(Math.Clamp(s.NoticeMinutes, 0, 30));

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
}
