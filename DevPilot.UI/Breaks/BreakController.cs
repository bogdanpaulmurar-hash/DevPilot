using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using DevPilot.Core.Breaks;
using DevPilot.Core.Interfaces;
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
    private readonly ILogger<BreakController> _log;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<BreakOverlayWindow> _overlays = [];
    private BreakCardWindow? _card;
    private IReadOnlyList<BreakStep> _plan = [];
    private int _manualStep = -1;
    private DateTime _lastCallProbe = DateTime.MinValue;
    private IReadOnlyList<string> _callApps = [];
    private bool _running;

    public BreakScheduler Scheduler { get; }
    public BreakLog Log { get; }

    public BreakController(IConfigStore config, IBreakProbes probes, ILogger<BreakController> log)
    {
        _config = config;
        _probes = probes;
        _log = log;
        Scheduler = new BreakScheduler(config.Current.Breaks);
        Log = new BreakLog(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DevPilot", "breaks.jsonl"));
        _timer.Tick += (_, _) => Tick();
        config.Changed += (_, area) =>
        {
            if (area is ConfigArea.All or ConfigArea.Breaks)
                Application.Current?.Dispatcher.BeginInvoke(() => { Scheduler.UpdateSettings(Settings); Tick(); });
        };
    }

    private BreakSettings Settings => _config.Current.Breaks;

    public void Start()
    {
        if (_running) return;
        _running = true;
        _timer.Start();
        Tick();
    }

    public void Stop()
    {
        _running = false;
        _timer.Stop();
        CloseCard();
        CloseOverlays();
    }

    // ── Status for the page and the tray ─────────────────────────────────
    public IReadOnlyList<string> CallApps => _callApps;
    public bool InCall => _callApps.Count > 0;

    public string Status
    {
        get
        {
            var s = Settings;
            var now = DateTime.Now;
            if (!s.Enabled) return "Off";
            if (s.PausedUntil is { } p && now < p) return $"Paused until {p:HH:mm}" + (p.Date != now.Date ? $" ({p:ddd})" : string.Empty);
            if (!BreakScheduler.IsWorkTime(s, now)) return $"Outside working hours ({s.WorkFrom}–{s.WorkTo})";
            if (Scheduler.Current is { } r)
                return Scheduler.Phase switch
                {
                    BreakPhase.Running => $"{r.Name}: {BreakPlan.Clock(Scheduler.EndsAt - now)} left",
                    BreakPhase.Deferred => $"{r.Name} waits until the call ends",
                    _ => $"{r.Name} in {BreakPlan.Clock(Scheduler.CurrentDueAt - now)}",
                };
            if (Scheduler.Next() is { } n) return $"Next: {n.Rule.Name} in {Minutes(n.DueAt - now)}";
            return Settings.Rules.Any(r => r.Enabled) ? "Starting…" : "No reminder is turned on";
        }
    }

    public string CallStatus => !Settings.DetectCalls ? "Call detection is off."
        : InCall ? "In a call now: " + string.Join(", ", _callApps)
        : "No call right now.";

    public BreakDaySummary Today => Log.Today(DateTime.Now);

    /// <summary>The rule "Take a break now" uses: the longest break that is turned on.</summary>
    public BreakRule? MainRule => Settings.Rules.Where(r => r.Enabled).OrderByDescending(r => r.DurationMinutes).FirstOrDefault()
                                  ?? Settings.Rules.OrderByDescending(r => r.DurationMinutes).FirstOrDefault();

    // ── Actions ──────────────────────────────────────────────────────────
    public void TakeBreakNow(BreakRule? rule = null)
    {
        rule ??= MainRule;
        if (rule is null) { Notifier.Info("Breaks", "Add a reminder on the Breaks page first."); return; }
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

    public bool IsPaused => Settings.PausedUntil is { } p && DateTime.Now < p;

    private void Postpone(int minutes)
    {
        var rule = Scheduler.Current;
        if (rule is null || !Scheduler.Postpone(minutes, DateTime.Now)) return;
        Log.Add(new BreakLogEntry(DateTime.Now, rule.Name, BreakOutcome.Postponed, minutes));
        _log.LogInformation("Break {Rule} postponed {Minutes} min (in call: {Call})", rule.Name, minutes, InCall);
        CloseCard();
        Changed();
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
        Log.Add(new BreakLogEntry(DateTime.Now, rule.Name, BreakOutcome.Completed, rule.DurationMinutes));
        CloseCard();
        CloseOverlays();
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
        Log.Add(new BreakLogEntry(now, rule.Name, BreakOutcome.Skipped, 0));
        _log.LogInformation("Break {Rule} skipped ({Count} today)", rule.Name, used + 1);
        CloseOverlays();
        Notifier.Info("Break skipped", $"{rule.Name} comes back in {Math.Min(Settings.SkipRetryMinutes, rule.EveryMinutes)} min.");
        Changed();
    }

    // ── Tick ─────────────────────────────────────────────────────────────
    private void Tick()
    {
        try
        {
            var s = Settings;
            Scheduler.UpdateSettings(s);
            var now = DateTime.Now;
            if (s.Enabled && s.DetectCalls && now - _lastCallProbe >= TimeSpan.FromSeconds(2))
            {
                _lastCallProbe = now;
                _callApps = _probes.ActiveCallApps(s.IgnoredMicApps);
            }
            else if (!s.DetectCalls) _callApps = [];

            var events = Scheduler.Tick(new BreakInputs(now, s.Enabled ? _probes.RealIdle() : TimeSpan.Zero, InCall));
            foreach (var e in events) Handle(e);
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
                if (e.Reason == BreakEndReason.Idle) Log.Add(new BreakLogEntry(e.At, e.Rule.Name, BreakOutcome.Idle, e.Rule.DurationMinutes));
                break;
            case BreakEventKind.Started:
                CloseCard();
                ShowBreak(e.Rule);
                break;
            case BreakEventKind.Ended:
                CloseOverlays();
                CloseCard();
                var outcome = e.Reason switch
                {
                    BreakEndReason.Completed => BreakOutcome.Completed,
                    BreakEndReason.Idle => BreakOutcome.Idle,
                    _ => (BreakOutcome?)null,
                };
                if (outcome is { } o) Log.Add(new BreakLogEntry(e.At, e.Rule.Name, o, e.Rule.DurationMinutes));
                break;
            case BreakEventKind.Deferred:
                Log.Add(new BreakLogEntry(e.At, e.Rule.Name, BreakOutcome.Deferred, 0));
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
        var next = _plan.Count > index + 1 ? "Next: " + _plan[index + 1].Title : string.Empty;
        string steps = step is null ? string.Empty : string.Join(Environment.NewLine, step.Steps.Select(l => "·  " + l));
        string stepClock = step is null ? string.Empty : BreakPlan.Clock(step.End - elapsed);
        double progress = total.TotalSeconds <= 0 ? 1 : Math.Clamp(elapsed / total, 0, 1);
        int skips = Log.SkipsToday(now);
        string skipLabel = SkipPolicy.NeedsTypedConfirmation(Settings, skips) ? "Hold to skip (then type “skip”)"
            : $"Hold to skip · {Settings.SkipsPerDay - skips} left today";

        if (_overlays.Count > 0)
        {
            foreach (var o in _overlays)
            {
                o.SetTime(BreakPlan.Clock(left), progress);
                if (step is not null) o.SetStep(step.Title, steps, stepClock, next, index < _plan.Count - 1);
                o.SetSkipLabel(skipLabel);
                o.HoldTime = TimeSpan.FromSeconds(Settings.SkipHoldSeconds);
            }
            KeepFocus();
        }
        else if (_card is not null)
        {
            _card.SetCountdown(BreakPlan.Clock(left));
            _card.SetContent("running:" + rule.Id, Glyph(rule), rule.Name, step is null ? rule.Message : step.Title, steps, null,
                [("Done", true, Done)]);
        }
    }

    // ── Notice ───────────────────────────────────────────────────────────
    private void ShowNotice()
    {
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
        if (!deferred || !InCall) buttons.Add(("Start now", true, StartNow));
        foreach (var m in choices) buttons.Add(($"+{m} min", false, () => Postpone(m)));

        string kind = BreakCatalog.KindLabel(rule.Kind).ToLowerInvariant();
        string title = deferred ? $"{rule.Name} is due" : $"{rule.Name} in {BreakPlan.Clock(Scheduler.CurrentDueAt - now)}";
        string detail = $"{char.ToUpperInvariant(kind[0])}{kind[1..]} of {rule.DurationMinutes} min" + ExerciseSummary(rule);
        string? hint = InCall ? "You are in a call: the break waits until it ends, postponing is not limited."
            : deferred ? "Your call ended. The break starts soon."
            : choices.Count == 0 ? "Postponed the maximum time; the break starts when the time is up."
            : $"You can still postpone {Scheduler.PostponeLeft()} min.";
        string key = $"notice:{rule.Id}:{deferred}:{InCall}:{string.Join(',', choices)}";
        _card.SetContent(key, Glyph(rule), title, detail, null, hint, buttons);
        _card.SetCountdown(deferred ? string.Empty : BreakPlan.Clock(Scheduler.CurrentDueAt - now));
    }

    private string ExerciseSummary(BreakRule rule)
    {
        var names = rule.ExerciseIds.Select(id => Settings.Exercises.FirstOrDefault(e => e.Id == id)?.Name).Where(n => n is not null).ToList();
        return names.Count == 0 ? string.Empty : " · " + string.Join(", ", names);
    }

    private BreakCardWindow NewCard()
    {
        var card = new BreakCardWindow();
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
        _plan = BreakPlan.Build(rule, Settings.Exercises);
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
        string foot = BreakCatalog.Disclaimer;
        foreach (var screen in screens)
        {
            var o = new BreakOverlayWindow(screen, Settings.OverlayOpacity) { HoldTime = TimeSpan.FromSeconds(Settings.SkipHoldSeconds) };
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
    }

    /// <summary>For the CI screenshots: the notice and the overlay of a rule, without the scheduler.</summary>
    internal (Window Card, Window Overlay) Preview(BreakRule rule)
    {
        var card = new BreakCardWindow();
        card.SetContent("preview", Glyph(rule), $"{rule.Name} in 2:00", $"Break of {rule.DurationMinutes} min" + ExerciseSummary(rule),
            null, "You can still postpone 30 min.",
            [("Start now", true, () => { }), ("+5 min", false, () => { }), ("+10 min", false, () => { }), ("+15 min", false, () => { })]);
        card.SetCountdown("2:00");
        var plan = BreakPlan.Build(rule, Settings.Exercises);
        var overlay = new BreakOverlayWindow(new ScreenInfo("preview", 0, 0, 1280, 800, true), Settings.OverlayOpacity);
        overlay.SetBreak(rule.Name, rule.Message, BreakCatalog.Disclaimer, plan.Count > 1);
        overlay.SetTime("7:42", 0.04);
        if (plan.Count > 0)
            overlay.SetStep(plan[0].Title, string.Join(Environment.NewLine, plan[0].Steps.Select(l => "·  " + l)), "2:42",
                plan.Count > 1 ? "Next: " + plan[1].Title : string.Empty, plan.Count > 1);
        overlay.SetSkipLabel($"Hold to skip · {Settings.SkipsPerDay} left today");
        return (card, overlay);
    }
}
