using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using DevPilot.Core.Breaks;
using DevPilot.Core.Interfaces;
using DevPilot.Core.Rehab;
using DevPilot.Models;
using DevPilot.UI.Mvvm;
using DevPilot.UI.Services;
using Microsoft.Extensions.Logging;

namespace DevPilot.UI.Breaks;

/// <summary>
/// Runs the break reminders: ticks the scheduler every second with the real idle time and the call state, shows
/// the notice card, the overlay on the chosen monitors (or a card for short reminders), and logs what happened.
/// </summary>
public sealed class BreakController : ObservableObject
{
    private const string GlyphBreak = "";
    private const string GlyphPosture = "";
    private const string GlyphClock = "";

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();

    private readonly IConfigStore _config;
    private readonly IBreakProbes _probes;
    private readonly ICalendarSource _calendar;
    private readonly IAppPauser _pauser;
    private readonly RehabService _rehab;
    private DateTime _lastRehabSync = DateTime.MinValue;
    private bool _rehabBusy;
    private CheckinWindow? _checkinWin;
    private string _checkinSlot = string.Empty;
    private DateTime? _lastCheckinShown;
    private string _lastCheckinSlot = string.Empty;
    private int _checkinWaitMinutes;
    private DateTime _lastAnswerPoll = DateTime.MinValue;
    private bool _pollBusy;
    private string _rehabStatus = string.Empty;
    private readonly ILogger<BreakController> _log;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<BreakOverlayWindow> _overlays = [];
    private BreakCardWindow? _card;
    private IReadOnlyList<BreakStep> _plan = [];
    private int _manualStep = -1;
    private DateTime _lastCallProbe = DateTime.MinValue;
    private DateTime _lastCallSeen = DateTime.MinValue;
    private IReadOnlyList<string> _callApps = [];
    private bool _running;
    private Task _appTask = Task.CompletedTask; // closing and reopening apps run one after the other

    public BreakScheduler Scheduler { get; }
    public BreakLog Log { get; }
    public PainLog Pain { get; }
    /// <summary>Raised after an entry was added to the history.</summary>
    public event EventHandler? HistoryChanged;

    public BreakController(IConfigStore config, IBreakProbes probes, ICalendarSource calendar, IAppPauser pauser, RehabService rehab, ILogger<BreakController> log)
    {
        _rehab = rehab;
        _config = config;
        _probes = probes;
        _calendar = calendar;
        _pauser = pauser;
        _log = log;
        Scheduler = new BreakScheduler(config.Current.Breaks)
        {
            CalendarBlock = (start, length) => CalendarGate.BlockedUntil(_calendar.Events(start.AddHours(-1), start.AddHours(24)), Settings.Calendar, start, length),
        };
        Log = new BreakLog(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DevPilot", "breaks.jsonl"));
        Pain = new PainLog(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DevPilot", "breaks-pain.jsonl"));
        Log.Added += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() => HistoryChanged?.Invoke(this, EventArgs.Empty));
        _timer.Tick += (_, _) => Tick();
        config.Changed += (_, area) =>
        {
            if (area is ConfigArea.All or ConfigArea.Breaks)
                Application.Current?.Dispatcher.BeginInvoke(() => { Scheduler.UpdateSettings(Settings); Tick(); });
        };
    }

    private BreakSettings Settings => _config.Current.Breaks;
    private string Lang => Settings.Language;
    private string T(string key, params object[] args) => BreakText.Get(Lang, key, args);

    public void Start()
    {
        if (_running) return;
        _running = true;
        _pauser.Recover();
        _timer.Start();
        Tick();
    }

    public void Stop()
    {
        _running = false;
        _timer.Stop();
        CloseCheckin();
        CloseCard();
        CloseOverlays();
        _calendar.SetEnabled(false);
        _pauser.Reopen();
    }

    // ── Status for the page and the tray ─────────────────────────────────
    public IReadOnlyList<string> CallApps => _callApps;
    public bool InCall => _callApps.Count > 0 || InManualMeeting;

    // "I'm in a meeting": for when the call or the calendar is not detected. Runtime only, ends by itself.
    private DateTime? _meetingUntil;
    public bool InManualMeeting => _meetingUntil is { } u && DateTime.Now < u;
    public void StartMeeting(TimeSpan span)
    {
        _meetingUntil = DateTime.Now + span;
        Changed();
    }
    public void EndMeeting()
    {
        _meetingUntil = null;
        Changed();
    }

    public string Status
    {
        get
        {
            var s = Settings;
            var now = DateTime.Now;
            if (!s.Enabled) return T("off");
            if (s.PausedUntil is { } p && now < p) return T("pausedUntil", p.ToString("HH:mm") + (p.Date != now.Date ? $" ({p:ddd})" : string.Empty));
            if (!BreakScheduler.IsWorkTime(s, now)) return T("outsideHours", s.WorkFrom, s.WorkTo);
            if (Scheduler.Current is { } r)
                return Scheduler.Phase switch
                {
                    BreakPhase.Running => T("left", r.Name, BreakPlan.Clock(Scheduler.EndsAt - now)),
                    BreakPhase.Deferred => T(Scheduler.CalendarBlockedUntil is not null ? "waitsForMeeting" : "waitsForCall", r.Name),
                    _ => T("dueIn", r.Name, BreakPlan.Clock(Scheduler.CurrentDueAt - now)),
                };
            if (Scheduler.Next() is { } n) return T("next", n.Rule.Name, Minutes(n.DueAt - now));
            return Settings.Rules.Any(r => r.Enabled) ? T("starting") : T("noRule");
        }
    }

    public string CallStatus => InManualMeeting ? T("manualMeeting", _meetingUntil!.Value.ToString("HH:mm"))
        : !Settings.DetectCalls ? T("callsOff")
        : InCall ? T("inCall", string.Join(", ", _callApps))
        : T("noCall");

    public BreakDaySummary Today => Log.Today(DateTime.Now);

    /// <summary>The rule "Take a break now" uses: the longest break that is turned on.</summary>
    public BreakRule? MainRule => Settings.Rules.Where(r => r.Enabled).OrderByDescending(r => r.DurationMinutes).FirstOrDefault()
                                  ?? Settings.Rules.OrderByDescending(r => r.DurationMinutes).FirstOrDefault();

    // ── Actions ──────────────────────────────────────────────────────────
    public void TakeBreakNow(BreakRule? rule = null)
    {
        rule ??= MainRule;
        if (rule is null) { Notifier.Info(T("breaks"), T("addRuleFirst")); return; }
        if (!Scheduler.StartNow(DateTime.Now, rule)) return;
        CloseCard();
        ShowBreak(rule);
        Changed();
    }

    public void PauseFor(TimeSpan? span)
    {
        var now = DateTime.Now;
        Settings.PausedUntil = span is { } t ? now + t : now.Date.AddDays(1);
        _config.Touch(ConfigArea.Breaks);
        Changed();
    }

    public void Resume()
    {
        Settings.PausedUntil = null;
        _config.Touch(ConfigArea.Breaks);
        Changed();
    }

    /// <summary>"Start the program from now": every timer begins again (for a changed day, a late start, a different interval).</summary>
    public void ShiftProgram()
    {
        Scheduler.ResetAll(DateTime.Now);
        CloseCard();
        CloseOverlays();
        ReopenApps();
        Changed();
    }

    public string CalendarStatus => _calendar.Status;

    public bool IsPaused => Settings.PausedUntil is { } p && DateTime.Now < p;

    private void Postpone(int minutes)
    {
        var rule = Scheduler.Current;
        if (rule is null || !Scheduler.Postpone(minutes, DateTime.Now)) return;
        AddLog(new BreakLogEntry(DateTime.Now, rule.Name, BreakOutcome.Postponed, minutes));
        _log.LogInformation("Break {Rule} postponed {Minutes} min (in call: {Call})", rule.Name, minutes, InCall);
        CloseCard();
        Changed();
    }

    /// <summary>
    /// Runs a reminder as it would really appear: the notice with its countdown (and sound), then the break itself, with
    /// one exercise of the reminder; the next press takes the next exercise of its list. Test runs are not written to the
    /// history. Only inside work time, when no other reminder is on screen.
    /// </summary>
    public void TestReminder(BreakRule rule)
    {
        if (!Scheduler.IsCounting) { Notifier.Info(T("breaks"), T("testOutside")); return; }
        var exercises = rule.ExerciseIds.Select(id => Settings.Exercises.FirstOrDefault(e => e.Id == id && e.Enabled)).Where(e => e is not null).Select(e => e!).ToList();
        BreakRule? single = null;
        if (exercises.Count > 0)
        {
            _testNext.TryGetValue(rule.Id, out int n);
            var ex = exercises[n % exercises.Count];
            _testNext[rule.Id] = (n + 1) % exercises.Count;
            single = BreakCatalog.Copy(rule);
            single.Id = rule.Id;
            single.ExerciseIds = [ex.Id];
            single.AutoDuration = true;
        }
        var notice = BreakScheduler.Notice(Settings);
        if (!Scheduler.ForceNotice(rule, DateTime.Now, notice == TimeSpan.Zero ? TimeSpan.FromSeconds(3) : notice)) { Notifier.Info(T("breaks"), T("testBusy")); return; }
        _test = true;
        _testRule = single;
        Scheduler.TestDuration = single is null ? null : BreakPlan.DurationOf(single, Settings.Exercises);
        if (Settings.PlaySound) System.Media.SystemSounds.Asterisk.Play();
        ShowNotice();
        Changed();
    }

    private readonly Dictionary<string, int> _testNext = [];
    private BreakRule? _testRule;

    private bool _test;

    private void AddLog(BreakLogEntry entry)
    {
        if (_test) return;
        Log.Add(entry);
        // rehab profile: a finished or skipped break of the sheet's exercises goes to the shared journal
        if (Settings.Rehab.Enabled && Settings.Rules.FirstOrDefault(r => r.Name == entry.Rule) is { } rule
            && _rehab.LogOutcome(Settings, rule, entry.Outcome, entry.At) > 0)
            Task.Run(() => { try { _rehab.Flush(); } catch (Exception ex) { _log.LogDebug(ex, "Rehab flush failed"); } });
        // the next break of that reminder shows the next exercises of the pool
        if (Settings.Rehab.Enabled && entry.Outcome is (BreakOutcome.Completed or BreakOutcome.Skipped)
            && Settings.Rules.FirstOrDefault(r => r.Name == entry.Rule) is { } finished && RehabRotation.Rotate(finished, Settings.Rehab, RehabSheet.ActivePool(Settings)))
            _config.Touch(ConfigArea.Breaks);
    }

    /// <summary>Status line of the rehab card.</summary>
    public string RehabStatus => !Settings.Rehab.Enabled ? "Off"
        : !_rehab.Configured ? (_rehab.HasSecret ? "Enter the address of the sheet's web app." : "Save the secret and enter the address of the sheet's web app.")
        : string.IsNullOrEmpty(_rehabStatus) ? "Waiting for the first sync…" : _rehabStatus;

    /// <summary>A "how does the back feel" note: kept locally, and sent to the shared journal when the rehab profile is on.</summary>
    public void AddPainNote(int score)
    {
        var now = DateTime.Now;
        Pain.Add(score, now);
        if (!Settings.Rehab.Enabled || !_rehab.Configured) return;
        _rehab.QueuePain(Settings, score, now);
        Task.Run(() => { try { _rehab.Flush(); } catch (Exception ex) { _log.LogDebug(ex, "Rehab flush failed"); } });
    }

    /// <summary>Today's medicines and physio package (blocking; call from a background thread). Null when offline or not set up.</summary>
    public IReadOnlyList<TodayItem>? FetchRehabToday()
    {
        if (!Settings.Rehab.Enabled || !_rehab.Configured) return null;
        try { return _rehab.FetchToday(DateTime.Now); }
        catch (Exception ex) { _log.LogDebug(ex, "Rehab today read failed"); return null; }
    }

    /// <summary>Writes a ticked medicine or exercise to the journal now (retried from the outbox when offline).</summary>
    public void RecordToday(TodayItem item, TodayState state)
    {
        if (!Settings.Rehab.Enabled) return;
        if (item.IsMedicine) _rehab.QueueMedicine(Settings, item.Key, DateTime.Now);
        else _rehab.QueueExercise(Settings, item.Key, state, DateTime.Now);
        Task.Run(() => { try { _rehab.Flush(); } catch (Exception ex) { _log.LogDebug(ex, "Rehab flush failed"); } });
    }

    public IReadOnlyList<RehabSummary>? FetchRehabSummaries()
    {
        if (!Settings.Rehab.Enabled || !_rehab.Configured) return null;
        try { return _rehab.FetchSummaries(); }
        catch (Exception ex) { _log.LogDebug(ex, "Rehab summaries read failed"); return null; }
    }

    public string RequestRehabSummary(bool weekly) => _rehab.RequestSummary(Settings, weekly, DateTime.Now);

    /// <summary>Adds an exercise to the sheet (blocking); the next sync brings it into the library.</summary>
    public string AddRehabExercise(string name, string how, IEnumerable<string> contexts) => _rehab.AddExercise(name, how, contexts);

    /// <summary>The last days of the shared journal (blocking; call from a background thread). Null when offline or not set up.</summary>
    public IReadOnlyList<RehabDay>? FetchRehabDays()
    {
        if (!Settings.Rehab.Enabled || !_rehab.Configured) return null;
        try { return _rehab.FetchDays(DateTime.Now); }
        catch (Exception ex) { _log.LogDebug(ex, "Rehab journal read failed"); return null; }
    }

    public void SaveRehabSecret(string secret)
    {
        try { _rehab.SaveSecret(secret); _rehabStatus = string.Empty; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        {
            _log.LogWarning(ex, "Could not save the rehab secret");
        }
        OnPropertyChanged(nameof(RehabStatus));
    }

    // ── Rehab check-ins ──────────────────────────────────────────────────
    /// <summary>
    /// Morning and evening check-in on this computer. It waits during a call, a meeting or a running break and while the
    /// screen is locked, comes back every few minutes until answered, and stops as soon as the slot is answered on any device.
    /// </summary>
    private DayMode? _dayMode;
    private DateTime _dayModeDate = DateTime.MinValue;

    private void CheckinTick(DateTime now)
    {
        var r = Settings.Rehab;
        if (!r.Enabled) { _manualSlot = null; CloseCheckin(); return; }
        if (_manualSlot is not null && _checkinSlot == _manualSlot && (_checkinWin is not null || _checkinOpening)) return; // opened by hand
        if (!r.CheckinsEnabled) { CloseCheckin(); return; }
        var due = RehabCheckins.Due(now, r, _rehab.IsAnswered);
        if (due is null) { CloseCheckin(); return; }
        if (_rehab.Configured && !_pollBusy && now - _lastAnswerPoll >= TimeSpan.FromMinutes(2)) PollAnswers();
        if (_checkinWin is not null)
        {
            if (_checkinSlot != due.Value.Slot) CloseCheckin();
            return;
        }
        if (Settings.QuietWhileBlocked && (InCall || Scheduler.Blocked)) return;
        if (Scheduler.Current is not null && Scheduler.Phase == BreakPhase.Running) return;
        if (_lastCheckinSlot != due.Value.Slot) { _lastCheckinShown = null; _checkinWaitMinutes = 0; } // a new slot (the evening one) is asked at once
        if (_probes.IsLocked || !RehabCheckins.ShouldShow(now, _lastCheckinShown, _checkinWaitMinutes > 0 ? _checkinWaitMinutes : r.CheckinRepeatMinutes)) return;
        ShowCheckin(due.Value.Slot, due.Value.Evening, now);
    }

    private bool _checkinOpening;
    private string? _manualSlot;

    /// <summary>Opens the morning or evening check-in now, before its time; the slot is then answered for the day like any other.</summary>
    public string OpenCheckin(bool evening)
    {
        if (!Settings.Rehab.Enabled) return "Switch on the shared rehab sheet first.";
        var now = DateTime.Now;
        var slot = RehabCheckins.Slot(now, evening);
        if (_rehab.IsAnswered(slot)) return evening ? "The evening check-in is already answered today." : "The morning check-in is already answered today.";
        if (_checkinOpening) return "Opening…";
        CloseCheckin();
        _manualSlot = slot;
        ShowCheckin(slot, evening, now);
        return evening ? "Evening check-in opened in the corner." : "Morning check-in opened in the corner.";
    }

    private void ShowCheckin(string slot, bool evening, DateTime now)
    {
        if (_checkinOpening) return;
        _checkinSlot = slot;
        _lastCheckinSlot = slot;
        _lastCheckinShown = now;
        _checkinWaitMinutes = 0;
        _checkinOpening = true;
        // the plan of medicines comes from the sheet (blocking read): do it off the UI thread, then open the card
        Task.Run(() =>
        {
            IReadOnlyList<string>? meds = null;
            try { meds = _rehab.Configured ? _rehab.FetchMedsForCheckin(evening, DateTime.Now) : null; }
            catch (Exception ex) { _log.LogDebug(ex, "Rehab medicines read failed"); }
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _checkinOpening = false;
                if (_checkinSlot != slot || _checkinWin is not null) return;
                OpenCheckinWindow(slot, evening, meds);
            });
        });
    }

    private void OpenCheckinWindow(string slot, bool evening, IReadOnlyList<string>? medicines)
    {
        CheckinWindow? win = null;
        win = new CheckinWindow(Lang, evening,
            answer =>
            {
                _manualSlot = null;
                _rehab.QueueCheckin(Settings, slot, evening, answer, DateTime.Now);
                if (!evening && answer.Place is "birou" or "munca_acasa" or "acasa")
                    _dayMode = new DayMode(answer.Place!, !DayMode.IsWorkPlace(answer.Place) ? "fara" : (answer.Notify ?? "telefon"));
                Task.Run(() => { try { _rehab.Flush(); } catch (Exception ex) { _log.LogDebug(ex, "Rehab flush failed"); } });
                _rehabStatus = $"Check-in saved {DateTime.Now:HH:mm}";
                OnPropertyChanged(nameof(RehabStatus));
            },
            snooze =>
            {
                _manualSlot = null;
                if (ReferenceEquals(_checkinWin, win)) _checkinWin = null;
                // a chosen snooze (5/15/30/60 min) replaces the repeat time; closing without a choice keeps the repeat time
                if (snooze > 0) { _lastCheckinShown = DateTime.Now; _checkinWaitMinutes = snooze; }
            },
            medicines, evening && _dayMode?.Place == "munca_acasa");
        _checkinWin = win;
        win.Corner = Settings.NoticeCorner;
        win.Show();
    }

    private void CloseCheckin()
    {
        var w = _checkinWin;
        _checkinWin = null;
        w?.Close();
    }

    private void PollAnswers()
    {
        _pollBusy = true;
        _lastAnswerPoll = DateTime.Now;
        Task.Run(() =>
        {
            IReadOnlyList<string>? slots = null;
            try { slots = _rehab.FetchAnswered(); }
            catch (Exception ex) { _log.LogDebug(ex, "Rehab answer poll failed"); }
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _pollBusy = false;
                if (slots is not null) foreach (var s in slots) _rehab.MarkAnswered(s);
            });
        });
    }

    /// <summary>Reads the exercise list from the sheet and sends what waits; the result is applied on the UI thread.</summary>
    public void SyncRehab()
    {
        if (_rehabBusy || !_rehab.Configured) { OnPropertyChanged(nameof(RehabStatus)); return; }
        _rehabBusy = true;
        _lastRehabSync = DateTime.Now;
        Task.Run(() =>
        {
            IReadOnlyList<RehabExercise>? items = null;
            int waiting = 0;
            DayMode? mode = null;
            try { items = _rehab.Fetch(); waiting = _rehab.Flush(); mode = _rehab.FetchDayMode(DateTime.Now); }
            catch (Exception ex) { _log.LogWarning(ex, "Rehab sync failed"); }
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _rehabBusy = false;
                if (mode is not null) _dayMode = mode;
                if (items is null) _rehabStatus = "Offline or refused; will try again.";
                else if (items.Count == 0) _rehabStatus = "The sheet has no active exercises.";
                else
                {
                    RehabSheet.Apply(Settings, items);
                    Settings.Rehab.LastSync = DateTime.Now;
                    _config.Touch(ConfigArea.Breaks);
                    _rehabStatus = $"{items.Count} exercises from the sheet · synced {DateTime.Now:HH:mm}" + (waiting > 0 ? $" · {waiting} entries waiting to be sent" : string.Empty);
                }
                OnPropertyChanged(nameof(RehabStatus));
            });
        });
    }

    private void StartNow()
    {
        var rule = Scheduler.Current;
        if (rule is null || !Scheduler.StartNow(DateTime.Now)) return;
        CloseCard();
        ShowBreak(rule);
        Changed();
    }

    private void Done()
    {
        var rule = Scheduler.Complete(DateTime.Now);
        if (rule is null) return;
        AddLog(new BreakLogEntry(DateTime.Now, rule.Name, BreakOutcome.Completed, PlannedMinutes(rule)));
        CloseCard();
        CloseOverlays();
        ReopenApps();
        Changed();
    }

    private void OnSkip(BreakOverlayWindow from, string? typed)
    {
        var now = DateTime.Now;
        int used = Log.SkipsToday(now);
        if (SkipPolicy.NeedsTypedConfirmation(Settings, used))
        {
            if (typed is null) { from.AskForWord(); return; }
            if (!SkipPolicy.IsConfirmed(typed)) { from.RejectWord(); return; }
        }
        var rule = Scheduler.Skip(now);
        if (rule is null) return;
        AddLog(new BreakLogEntry(now, rule.Name, BreakOutcome.Skipped, 0));
        _log.LogInformation("Break {Rule} skipped ({Count} today)", rule.Name, used + 1);
        CloseOverlays();
        ReopenApps();
        Notifier.Info(T("breakSkipped"), T("comesBack", rule.Name, Math.Min(Settings.SkipRetryMinutes, rule.EveryMinutes)));
        Changed();
    }

    // ── Tick ─────────────────────────────────────────────────────────────
    private void Tick()
    {
        try
        {
            var s = Settings;
            Scheduler.UpdateSettings(s);
            _calendar.SetEnabled(s.Enabled && s.Calendar.Enabled);
            var now = DateTime.Now;
            if (s.Enabled && s.DetectCalls && now - _lastCallProbe >= TimeSpan.FromSeconds(2))
            {
                _lastCallProbe = now;
                var found = _probes.ActiveCallApps(s.IgnoredMicApps).ToList();
                if (CallDetection.ProbePresenting(s.DetectPresenting, Scheduler.Phase) && _probes.IsPresenting()) found.Add("presenting");
                if (Scheduler.Phase == BreakPhase.Running) _callApps = _callApps.Where(a => a != "presenting").ToList(); // never our own overlay
                if (found.Count > 0) { _callApps = found; _lastCallSeen = now; }
                else if (now - _lastCallSeen >= TimeSpan.FromSeconds(Math.Clamp(s.CallGraceSeconds, 0, 300))) _callApps = [];
            }
            else if (!s.DetectCalls) _callApps = [];

            if (_dayModeDate.Date != now.Date) { _dayMode = null; _dayModeDate = now.Date; } // the choice is per day
            CheckinTick(now);
            if (s.Enabled && s.Rehab.Enabled && !_rehabBusy && now - _lastRehabSync >= TimeSpan.FromMinutes(Math.Clamp(s.Rehab.SyncMinutes, 5, 1440)))
                SyncRehab();

            // At home, or when the phone owns the breaks today (chosen in the morning check-in), this computer stays quiet.
            if (!(s.Enabled && s.Rehab.Enabled && _dayMode is { LaptopBreaks: false }))
            {
                var events = Scheduler.Tick(new BreakInputs(now, s.Enabled ? _probes.RealIdle() : TimeSpan.Zero, InCall, s.Enabled && _probes.IsLocked));
                foreach (var e in events) Handle(e);
            }
            if (_test && Scheduler.Current is null) { _test = false; _testRule = null; Scheduler.TestDuration = null; }
            Refresh(now);
            Changed();
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Break tick failed");
        }
    }

    private void Handle(BreakEvent e)
    {
        switch (e.Kind)
        {
            case BreakEventKind.Notice:
                if (Settings.PlaySound) System.Media.SystemSounds.Asterisk.Play();
                ShowNotice();
                break;
            case BreakEventKind.NoticeClosed:
                CloseCard();
                if (e.Reason == BreakEndReason.Idle) AddLog(new BreakLogEntry(e.At, e.Rule.Name, BreakOutcome.Idle, e.Rule.DurationMinutes));
                break;
            case BreakEventKind.Started:
                AddLog(new BreakLogEntry(e.At, e.Rule.Name, BreakOutcome.Started, 0));
                CloseCard();
                ShowBreak(e.Rule);
                break;
            case BreakEventKind.Ended:
                CloseOverlays();
                ReopenApps();
                CloseCard();
                // Completed only when the program ran to its end; anything cut short is logged as interrupted, with the minutes done.
                int done = (int)Math.Max(0, (e.At - Scheduler.StartedAt).TotalMinutes);
                var entry = e.Reason switch
                {
                    BreakEndReason.Completed => new BreakLogEntry(e.At, e.Rule.Name, BreakOutcome.Completed, PlannedMinutes(e.Rule)),
                    BreakEndReason.Idle => new BreakLogEntry(e.At, e.Rule.Name, BreakOutcome.Idle, e.Rule.DurationMinutes),
                    _ => new BreakLogEntry(e.At, e.Rule.Name, BreakOutcome.Interrupted, done),
                };
                AddLog(entry);
                break;
            case BreakEventKind.Deferred:
                AddLog(new BreakLogEntry(e.At, e.Rule.Name, BreakOutcome.Deferred, 0));
                ShowNotice();
                break;
        }
    }

    private void Refresh(DateTime now)
    {
        var rule = Scheduler.Current;
        if (rule is null) return;
        if (Scheduler.Phase is BreakPhase.Notice or BreakPhase.Deferred)
        {
            if (QuietNow) { if (_card is not null) CloseCard(); return; }
            if (_card is null) ShowNotice();
            else UpdateNotice(now);
            return;
        }
        if (Scheduler.Phase != BreakPhase.Running) return;
        var total = Scheduler.EndsAt - Scheduler.StartedAt;
        var elapsed = now - Scheduler.StartedAt;
        var left = Scheduler.EndsAt - now;
        int auto = BreakPlan.StepAt(_plan, elapsed);
        int index = Math.Max(auto, _manualStep);
        if (_plan.Count > 0) index = Math.Min(index, _plan.Count - 1);
        var step = _plan.Count > 0 ? _plan[index] : null;
        var next = _plan.Count > index + 1 ? T("nextStep", _plan[index + 1].Title) : string.Empty;
        string steps = step is null ? string.Empty : string.Join(Environment.NewLine, step.Steps.Select(l => "·  " + l));
        string stepClock = step is null ? string.Empty : BreakPlan.Clock(step.End - elapsed);
        double progress = total.TotalSeconds <= 0 ? 1 : Math.Clamp(elapsed / total, 0, 1);
        int skips = Log.SkipsToday(now);
        string skipLabel = SkipPolicy.NeedsTypedConfirmation(Settings, skips) ? T("holdToSkipTyped")
            : T("holdToSkipLeft", Settings.SkipsPerDay - skips);

        if (_overlays.Count > 0)
        {
            foreach (var o in _overlays)
            {
                o.SetTime(BreakPlan.Clock(left), progress);
                if (step is not null) o.SetStep(step.Title, steps, stepClock, next, index < _plan.Count - 1, step.SetLabel, step.Animation, step.IsRest);
                o.SetSkipLabel(skipLabel);
                o.HoldTime = TimeSpan.FromSeconds(Settings.SkipHoldSeconds);
            }
            KeepFocus();
        }
        else if (_card is not null)
        {
            _card.SetCountdown(BreakPlan.Clock(left));
            _card.SetContent("running:" + rule.Id, Glyph(rule), rule.Name, step is null ? rule.Message : step.Title, steps, null,
                [(T("done"), true, Done)]);
        }
    }

    // ── Notice ───────────────────────────────────────────────────────────
    /// <summary>Quiet mode: during a call, presentation or meeting no card is shown.</summary>
    private bool QuietNow => Settings.QuietWhileBlocked && Scheduler.Blocked;

    private void ShowNotice()
    {
        if (QuietNow) { CloseCard(); return; }
        _card ??= NewCard();
        UpdateNotice(DateTime.Now);
        _card.ShowQuietly();
    }

    private void UpdateNotice(DateTime now)
    {
        var rule = Scheduler.Current;
        if (rule is null || _card is null) return;
        bool deferred = Scheduler.Phase == BreakPhase.Deferred;
        var choices = Scheduler.PostponeChoices();
        var buttons = new List<(string, bool, Action)>();
        if (!deferred || !InCall) buttons.Add((T("startNow"), true, StartNow));
        foreach (var m in choices) buttons.Add((T("plusMin", m), false, () => Postpone(m)));

                string title = deferred ? T("isDue", rule.Name) : T("dueIn", rule.Name, BreakPlan.Clock(Scheduler.CurrentDueAt - now));
        string detail = T("kindLine", KindLabel(rule.Kind), BreakPlan.DurationOf(rule, Settings.Exercises).TotalMinutes is var dm ? Math.Max(1, (int)Math.Ceiling(dm)) : rule.DurationMinutes) + ExerciseSummary(rule);
        string? hint = InCall ? T("hintCall")
            : Scheduler.CalendarBlockedUntil is not null ? T("hintMeeting")
            : deferred ? T("hintCallEnded")
            : choices.Count == 0 ? T("hintMax")
            : T("hintLeft", Scheduler.PostponeLeft());
        string key = $"notice:{rule.Id}:{deferred}:{InCall}:{string.Join(',', choices)}";
        _card.SetContent(key, Glyph(rule), title, detail, null, hint, buttons);
        _card.SetCountdown(deferred ? string.Empty : BreakPlan.Clock(Scheduler.CurrentDueAt - now));
    }

    private string ExerciseSummary(BreakRule rule)
    {
        if (_test && _testRule is not null && _testRule.Id == rule.Id) rule = _testRule;
        var names = rule.ExerciseIds.Select(id => Settings.Exercises.FirstOrDefault(e => e.Id == id && e.Enabled)?.Name).Where(n => n is not null).ToList();
        return names.Count == 0 ? string.Empty : " · " + string.Join(", ", names);
    }

    private BreakCardWindow NewCard()
    {
        var card = new BreakCardWindow { Corner = Settings.NoticeCorner };
        card.Closed += (_, _) => { if (_card == card) _card = null; };
        return card;
    }

    private void CloseCard()
    {
        var c = _card;
        _card = null;
        c?.Close();
    }

    // ── Break ────────────────────────────────────────────────────────────
    private void ShowBreak(BreakRule rule)
    {
        CloseOverlays();
        CloseAppsFor(rule);
        _plan = BreakPlan.Build(_test && _testRule is not null ? _testRule : rule, Settings.Exercises, Lang);
        _manualStep = -1;
        _log.LogInformation("Break {Rule} started ({Minutes} min)", rule.Name, rule.DurationMinutes);
        if (rule.Display == BreakDisplay.Card)
        {
            _card ??= NewCard();
            _card.ShowQuietly();
            Refresh(DateTime.Now);
            return;
        }
        var screens = ChooseScreens();
        if (screens.Count == 0)
        {
            // Every monitor is excluded (or shows a call app): fall back to the card so the break is not silent.
            _card ??= NewCard();
            _card.ShowQuietly();
            Refresh(DateTime.Now);
            return;
        }
        string foot = T("disclaimer");
        foreach (var screen in screens)
        {
            var o = new BreakOverlayWindow(screen, Settings.OverlayOpacity) { HoldTime = TimeSpan.FromSeconds(Settings.SkipHoldSeconds) };
            o.SetTexts(T("nextExercise"), T("holdToSkip"), T("typeSkip"), T("endBreak"));
            o.SetBreak(rule.Name, rule.Message, foot, _plan.Count > 1);
            o.SkipRequested += (_, typed) => OnSkip(o, typed);
            o.NextRequested += (_, _) =>
            {
                int cur = Math.Max(BreakPlan.StepAt(_plan, DateTime.Now - Scheduler.StartedAt), _manualStep);
                _manualStep = Math.Min(cur + 1, _plan.Count - 1);
                Refresh(DateTime.Now);
            };
            o.Show();
            _overlays.Add(o);
        }
        Refresh(DateTime.Now);
        _overlays[0].Activate();
    }

    /// <summary>Teams and the like: only when the rule asks for it, never in a call or a meeting, off the UI thread.</summary>
    private void CloseAppsFor(BreakRule rule)
    {
        if (!rule.CloseApps || InCall || Scheduler.CalendarBlockedUntil is not null) return;
        var apps = Settings.PauseApps.Where(a => a.Enabled).ToList();
        if (apps.Count == 0) return;
        _appTask = _appTask.ContinueWith(_ => _pauser.Close(apps), TaskScheduler.Default);
    }

    private void ReopenApps() => _appTask = _appTask.ContinueWith(_ => _pauser.Reopen(), TaskScheduler.Default);

    private int PlannedMinutes(BreakRule rule) => Math.Max(1, (int)Math.Round(BreakPlan.DurationOf(rule, Settings.Exercises).TotalMinutes));

    private IReadOnlyList<ScreenInfo> ChooseScreens()
    {
        var s = Settings;
        try
        {
            var all = _probes.Screens();
            var withCalls = s.SkipMonitorsWithCallApps ? _probes.MonitorsWithWindowsOf(s.CallApps) : [];
            return OverlayScreens.Choose(all, s, withCalls);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Could not read the monitors");
            return [];
        }
    }

    /// <summary>While the overlay is up, typing goes to it, unless the foreground window is on a monitor left free.</summary>
    private void KeepFocus()
    {
        var fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || _overlays.Any(o => o.Handle == fg)) return;
        var (mon, _) = Native.MonitorOfWindow(fg);
        var covering = _overlays.FirstOrDefault(o => o.Screen.Left == mon.Left && o.Screen.Top == mon.Top);
        if (covering is null) return;
        covering.FitScreen();
        covering.Activate();
    }

    private void CloseOverlays()
    {
        foreach (var o in _overlays.ToList()) o.Close();
        _overlays.Clear();
    }

    // ── Monitors ─────────────────────────────────────────────────────────
    public IReadOnlyList<ScreenInfo> Screens()
    {
        try { return _probes.Screens(); }
        catch (Exception) { return []; }
    }

    /// <summary>Shows each monitor's number for a few seconds.</summary>
    public void IdentifyMonitors()
    {
        var screens = Screens();
        var windows = new List<Window>();
        for (int i = 0; i < screens.Count; i++)
        {
            var sc = screens[i];
            var w = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true, Topmost = true, ShowInTaskbar = false,
                ShowActivated = false, ResizeMode = ResizeMode.NoResize, Width = 220, Height = 160,
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(0xD0, 0, 0, 0)),
                Content = new System.Windows.Controls.TextBlock
                {
                    Text = (i + 1).ToString(), FontSize = 96, Foreground = System.Windows.Media.Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                },
            };
            w.SourceInitialized += (_, _) =>
            {
                var h = new WindowInteropHelper(w).Handle;
                Native.SetWindowPos(h, IntPtr.Zero, sc.Left + 40, sc.Top + 40, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
            };
            w.Show();
            windows.Add(w);
        }
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += (_, _) => { t.Stop(); foreach (var w in windows) w.Close(); };
        t.Start();
    }

    // ── Helpers ──────────────────────────────────────────────────────────
    private string KindLabel(BreakKind k) => T(k switch
    {
        BreakKind.Posture => "kindPosture",
        BreakKind.Exercise => "kindExercise",
        BreakKind.Micro => "kindMicro",
        _ => "kindBreak",
    });

    private static string Glyph(BreakRule r) => r.Kind switch
    {
        BreakKind.Posture => GlyphPosture,
        BreakKind.Micro => GlyphClock,
        _ => GlyphBreak,
    };

    private static string Minutes(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        int m = (int)Math.Ceiling(t.TotalMinutes);
        return m >= 60 ? $"{m / 60} h {m % 60:00} min" : $"{m} min";
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(CallStatus));
        OnPropertyChanged(nameof(InCall));
        OnPropertyChanged(nameof(IsPaused));
        OnPropertyChanged(nameof(RehabStatus));
    }

    /// <summary>For the CI screenshots: the notice and the overlay of a rule, without the scheduler.</summary>
    internal (Window Card, Window Overlay) Preview(BreakRule rule)
    {
        var card = new BreakCardWindow();
        card.SetContent("preview", Glyph(rule), T("dueIn", rule.Name, "2:00"), T("kindLine", KindLabel(rule.Kind), rule.DurationMinutes) + ExerciseSummary(rule),
            null, T("hintLeft", 30),
            [(T("startNow"), true, () => { }), (T("plusMin", 5), false, () => { }), (T("plusMin", 10), false, () => { }), (T("plusMin", 15), false, () => { })]);
        card.SetCountdown("2:00");
        var plan = BreakPlan.Build(rule, Settings.Exercises, Lang);
        var overlay = new BreakOverlayWindow(new ScreenInfo("preview", 0, 0, 1280, 800, true), Settings.OverlayOpacity);
        overlay.SetTexts(T("nextExercise"), T("holdToSkip"), T("typeSkip"), T("endBreak"));
        overlay.SetBreak(rule.Name, rule.Message, T("disclaimer"), plan.Count > 1);
        overlay.SetTime("7:42", 0.04);
        if (plan.Count > 0)
            overlay.SetStep(plan[0].Title, string.Join(Environment.NewLine, plan[0].Steps.Select(l => "·  " + l)), "2:42",
                plan.Count > 1 ? T("nextStep", plan[1].Title) : string.Empty, plan.Count > 1, plan[0].SetLabel, plan[0].Animation);
        overlay.SetSkipLabel(T("holdToSkipLeft", Settings.SkipsPerDay));
        return (card, overlay);
    }
}
