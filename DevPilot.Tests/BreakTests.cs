using DevPilot.Core.Breaks;
using DevPilot.Core.Config;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class BreakTests
{
    // Monday 2026-12-07 09:00
    private static readonly DateTime T0 = new(2026, 12, 7, 9, 0, 0);

    private static BreakSettings Settings(params BreakRule[] rules)
    {
        var s = new BreakSettings { Enabled = true, WorkFrom = "08:00", WorkTo = "18:00", NoticeMinutes = 2, SeedVersion = BreakCatalog.CurrentSeed };
        s.Rules.AddRange(rules);
        BreakCatalog.Normalize(s);
        return s;
    }

    private static BreakRule Posture() => new() { Id = "p", Name = "Posture", Kind = BreakKind.Posture, EveryMinutes = 25, DurationMinutes = 1 };
    private static BreakRule Long() => new() { Id = "b", Name = "Break", Kind = BreakKind.Break, EveryMinutes = 50, DurationMinutes = 8 };

    private static List<BreakEvent> Run(BreakScheduler s, DateTime from, DateTime to, Func<DateTime, bool>? inCall = null, Func<DateTime, TimeSpan>? idle = null)
    {
        var all = new List<BreakEvent>();
        for (var t = from; t <= to; t = t.AddSeconds(15))
            all.AddRange(s.Tick(new BreakInputs(t, idle?.Invoke(t) ?? TimeSpan.Zero, inCall?.Invoke(t) ?? false)));
        return all;
    }

    [Fact]
    public void Notice_comes_before_the_break_and_the_break_runs_for_its_duration()
    {
        var s = new BreakScheduler(Settings(Long()));
        var ev = Run(s, T0, T0.AddMinutes(60));
        var notice = ev.First(e => e.Kind == BreakEventKind.Notice);
        var start = ev.First(e => e.Kind == BreakEventKind.Started);
        var end = ev.First(e => e.Kind == BreakEventKind.Ended);
        Assert.Equal(T0.AddMinutes(48), notice.At);
        Assert.Equal(T0.AddMinutes(50), start.At);
        Assert.Equal(T0.AddMinutes(58), end.At);
        Assert.Equal(BreakEndReason.Completed, end.Reason);
        Assert.Equal(T0.AddMinutes(108), s.DueAt("b"));
    }

    [Fact]
    public void A_postponed_longer_break_is_not_merged_back_by_a_shorter_one_that_is_due()
    {
        var p = Posture(); p.EveryMinutes = 48;
        var s = new BreakScheduler(Settings(p, Long()));
        Run(s, T0, T0.AddMinutes(46));
        Assert.Equal("b", s.Current?.Id); // merged into the longer break
        var at = T0.AddMinutes(46).AddSeconds(15);
        Assert.True(s.Postpone(5, at));
        var ev = Run(s, at.AddSeconds(15), at.AddMinutes(2));
        Assert.DoesNotContain(ev, e => e.Rule.Id == "b");
        Assert.True(s.DueAt("b") >= at.AddMinutes(5));
    }

    [Fact]
    public void Posture_due_close_to_a_longer_break_is_merged_into_it()
    {
        var p = Posture(); p.EveryMinutes = 48;
        var s = new BreakScheduler(Settings(p, Long()));
        var ev = Run(s, T0, T0.AddMinutes(60));
        var starts = ev.Where(e => e.Kind == BreakEventKind.Started).ToList();
        Assert.Single(starts);
        Assert.Equal("b", starts[0].Rule.Id);
        Assert.Equal(T0.AddMinutes(48), starts[0].At); // the break moved up to the posture time
        // The break also reset the posture timer.
        Assert.Equal(starts[0].At.AddMinutes(8).AddMinutes(48), s.DueAt("p"));
    }

    [Fact]
    public void Postpone_is_capped_outside_calls()
    {
        var s = new BreakScheduler(Settings(Long()));
        Run(s, T0, T0.AddMinutes(48));
        Assert.Equal(BreakPhase.Notice, s.Phase);
        Assert.Equal([5, 10, 15], s.PostponeChoices());
        Assert.True(s.Postpone(15, T0.AddMinutes(48)));
        Assert.Equal(T0.AddMinutes(65), s.DueAt("b"));
        Run(s, T0.AddMinutes(48), T0.AddMinutes(63));
        Assert.Equal(BreakPhase.Notice, s.Phase);
        Assert.True(s.Postpone(15, T0.AddMinutes(63)));
        Run(s, T0.AddMinutes(63), T0.AddMinutes(78));
        Assert.Equal(BreakPhase.Notice, s.Phase);
        Assert.Empty(s.PostponeChoices()); // 30 min used
        Assert.False(s.Postpone(5, T0.AddMinutes(78)));
        Assert.Equal(0, s.PostponeLeft());
    }

    [Fact]
    public void Partial_cap_offers_only_the_choices_that_fit()
    {
        var s = new BreakScheduler(Settings(Long()));
        Run(s, T0, T0.AddMinutes(48));
        Assert.True(s.Postpone(15, T0.AddMinutes(48)));
        Run(s, T0.AddMinutes(48), T0.AddMinutes(63));
        Assert.True(s.Postpone(10, T0.AddMinutes(63)));
        Run(s, T0.AddMinutes(63), T0.AddMinutes(73));
        Assert.Equal([5], s.PostponeChoices());
    }

    [Fact]
    public void A_call_defers_the_break_and_postpone_is_not_capped()
    {
        var s = new BreakScheduler(Settings(Long()));
        bool Call(DateTime t) => t >= T0.AddMinutes(40) && t < T0.AddMinutes(90);
        var ev = Run(s, T0, T0.AddMinutes(89), Call);
        Assert.DoesNotContain(ev, e => e.Kind == BreakEventKind.Started);
        Assert.DoesNotContain(ev, e => e.Kind == BreakEventKind.Notice);
        Assert.Contains(ev, e => e.Kind == BreakEventKind.Deferred);
        Assert.Equal(BreakPhase.Deferred, s.Phase);
        Assert.Equal([5, 10, 15], s.PostponeChoices());

        // After the call: a new notice, then the break (2 min after the call + notice).
        var after = Run(s, T0.AddMinutes(90), T0.AddMinutes(100), Call);
        Assert.Equal(BreakEventKind.Notice, after[0].Kind);
        var start = after.First(e => e.Kind == BreakEventKind.Started);
        Assert.Equal(T0.AddMinutes(92), start.At);
    }

    [Fact]
    public void A_call_that_starts_during_the_notice_removes_it_and_waits_silently()
    {
        var s = new BreakScheduler(Settings(Long()));
        Run(s, T0, T0.AddMinutes(48));
        Assert.Equal(BreakPhase.Notice, s.Phase);
        var ev = s.Tick(new BreakInputs(T0.AddMinutes(48).AddSeconds(15), TimeSpan.Zero, InCall: true));
        Assert.Contains(ev, e => e.Kind == BreakEventKind.Deferred);
        Assert.Equal(BreakPhase.Deferred, s.Phase);
        Assert.True(s.Blocked);
    }

    [Fact]
    public void With_quiet_mode_off_the_notice_is_still_shown_during_a_call()
    {
        var settings = Settings(Long());
        settings.QuietWhileBlocked = false;
        var s = new BreakScheduler(settings);
        var ev = Run(s, T0, T0.AddMinutes(49), t => t >= T0.AddMinutes(40));
        Assert.Contains(ev, e => e.Kind == BreakEventKind.Notice);
    }

    [Fact]
    public void A_call_during_a_running_break_lifts_it()
    {
        var s = new BreakScheduler(Settings(Long()));
        Run(s, T0, T0.AddMinutes(52));
        Assert.Equal(BreakPhase.Running, s.Phase);
        var ev = s.Tick(new BreakInputs(T0.AddMinutes(53), TimeSpan.Zero, InCall: true));
        Assert.Contains(ev, e => e.Kind == BreakEventKind.Ended && e.Reason == BreakEndReason.Call);
        Assert.Equal(BreakPhase.Deferred, s.Phase);
    }

    [Fact]
    public void Time_away_counts_as_the_break()
    {
        var s = new BreakScheduler(Settings(Posture(), Long()));
        // Away from 09:30 to 09:40 (10 min idle).
        TimeSpan Idle(DateTime t) => t >= T0.AddMinutes(30) && t <= T0.AddMinutes(40) ? t - T0.AddMinutes(30) : TimeSpan.Zero;
        var ev = Run(s, T0, T0.AddMinutes(41), idle: Idle);
        Assert.Equal(T0.AddMinutes(40).AddMinutes(50), s.DueAt("b"));
        Assert.DoesNotContain(ev, e => e.Kind == BreakEventKind.Started && e.Rule.Id == "b");
    }

    [Fact]
    public void Nothing_outside_working_hours_and_timers_restart_at_the_start_of_work()
    {
        var set = Settings(Long());
        set.WorkFrom = "09:30";
        var s = new BreakScheduler(set);
        var ev = Run(s, T0, T0.AddMinutes(29));
        Assert.Empty(ev);
        Assert.Null(s.DueAt("b"));
        Run(s, T0.AddMinutes(30), T0.AddMinutes(30));
        Assert.Equal(T0.AddMinutes(80), s.DueAt("b"));
    }

    [Fact]
    public void Pause_stops_reminders_until_the_time()
    {
        var set = Settings(Long());
        set.PausedUntil = T0.AddHours(2);
        var s = new BreakScheduler(set);
        Assert.Empty(Run(s, T0, T0.AddMinutes(119)));
        Run(s, T0.AddHours(2), T0.AddHours(2));
        Assert.Equal(T0.AddHours(2).AddMinutes(50), s.DueAt("b"));
    }

    [Fact]
    public void Skip_ends_the_break_and_brings_it_back_after_the_retry_time()
    {
        var set = Settings(Long());
        set.SkipRetryMinutes = 20;
        var s = new BreakScheduler(set);
        Run(s, T0, T0.AddMinutes(51));
        Assert.Equal(BreakPhase.Running, s.Phase);
        Assert.NotNull(s.Skip(T0.AddMinutes(51)));
        Assert.Equal(BreakPhase.Waiting, s.Phase);
        Assert.Equal(T0.AddMinutes(71), s.DueAt("b"));
    }

    [Fact]
    public void Take_a_break_now_starts_immediately()
    {
        var s = new BreakScheduler(Settings(Posture(), Long()));
        Run(s, T0, T0.AddMinutes(5));
        var rule = s.Next()!.Value.Rule;
        Assert.True(s.StartNow(T0.AddMinutes(5), s.Next()!.Value.Rule));
        Assert.Equal(BreakPhase.Running, s.Phase);
        Assert.Equal(T0.AddMinutes(5 + rule.DurationMinutes), s.EndsAt);
    }

    [Fact]
    public void Without_notice_the_break_starts_on_time()
    {
        var set = Settings(Long());
        set.NoticeMinutes = 0;
        var s = new BreakScheduler(set);
        var ev = Run(s, T0, T0.AddMinutes(51));
        Assert.DoesNotContain(ev, e => e.Kind == BreakEventKind.Notice);
        Assert.Equal(T0.AddMinutes(50), ev.First(e => e.Kind == BreakEventKind.Started).At);
    }

    [Fact]
    public void Disabling_closes_the_current_reminder()
    {
        var set = Settings(Long());
        var s = new BreakScheduler(set);
        Run(s, T0, T0.AddMinutes(48));
        Assert.Equal(BreakPhase.Notice, s.Phase);
        set.Enabled = false;
        var ev = s.Tick(new BreakInputs(T0.AddMinutes(49), TimeSpan.Zero, false));
        Assert.Contains(ev, e => e.Kind == BreakEventKind.NoticeClosed);
        Assert.Null(s.Current);
    }

    [Fact]
    public void Catalog_seeds_once_and_respects_deletions()
    {
        var s = new BreakSettings();
        BreakCatalog.Normalize(s);
        Assert.Equal(2, s.Rules.Count);
        Assert.Equal(BreakCatalog.SuggestedExercises().Count, s.Exercises.Count);
        s.Rules.Clear();
        s.Exercises.RemoveAll(e => e.Id == BreakCatalog.ExEyes);
        BreakCatalog.Normalize(s);
        Assert.Empty(s.Rules);
        Assert.DoesNotContain(s.Exercises, e => e.Id == BreakCatalog.ExEyes);
    }

    [Fact]
    public void Catalog_clamps_values_and_drops_unknown_exercises()
    {
        var s = new BreakSettings { SeedVersion = BreakCatalog.CurrentSeed, PostponeOptions = [0, 5, 5, 500], OverlayOpacity = 3, CallApps = [" Zoom.exe ", "zoom", ""] };
        s.Rules.Add(new BreakRule { EveryMinutes = 1, DurationMinutes = 0, ExerciseIds = ["nope"] });
        BreakCatalog.Normalize(s);
        Assert.Equal([5], s.PostponeOptions);
        Assert.Equal(0.95, s.OverlayOpacity);
        Assert.Equal(["Zoom"], s.CallApps);
        Assert.Equal(5, s.Rules[0].EveryMinutes);
        Assert.Equal(1, s.Rules[0].DurationMinutes);
        Assert.Empty(s.Rules[0].ExerciseIds);
    }

    [Fact]
    public void Presets_copy_rules()
    {
        var s = Settings(Long());
        var preset = BreakCatalog.BuiltInPresets().First(p => p.Id == BreakCatalog.PresetGentle);
        BreakCatalog.ApplyPreset(s, preset);
        Assert.Equal(preset.Rules.Count, s.Rules.Count);
        Assert.NotSame(preset.Rules[0], s.Rules[0]);
        Assert.Contains(s.Rules, r => r.EveryMinutes == 20);
        var mine = BreakCatalog.SaveAsPreset(s, "Mine");
        BreakCatalog.SaveAsPreset(s, "mine");
        Assert.Single(s.Presets);
        Assert.Equal(s.Rules.Count, mine.Rules.Count);
    }

    [Fact]
    public void Plan_places_exercises_and_fills_with_rest()
    {
        var lib = BreakCatalog.SuggestedExercises();
        var rule = new BreakRule { DurationMinutes = 10, ExerciseIds = [BreakCatalog.ExWalk, BreakCatalog.ExLegsUp] };
        var plan = BreakPlan.Build(rule, lib);
        Assert.Equal(3, plan.Count);
        Assert.Equal("Walk", plan[0].Title);
        Assert.Equal(TimeSpan.FromMinutes(3), plan[1].Start);
        Assert.Equal("Rest", plan[2].Title);
        Assert.Equal(TimeSpan.FromMinutes(10), plan[^1].End);
        Assert.Equal(1, BreakPlan.StepAt(plan, TimeSpan.FromMinutes(4)));

        var single = BreakPlan.Build(new BreakRule { DurationMinutes = 1, ExerciseIds = [BreakCatalog.ExEyes] }, lib);
        Assert.Single(single);
        Assert.Equal(TimeSpan.FromMinutes(1), single[0].Length);

        var cut = BreakPlan.Build(new BreakRule { DurationMinutes = 2, ExerciseIds = [BreakCatalog.ExWalk] }, lib);
        Assert.Equal(TimeSpan.FromMinutes(2), cut[0].Length);
        Assert.Equal("7:05", BreakPlan.Clock(TimeSpan.FromSeconds(425)));
    }

    [Fact]
    public void Idle_filter_ignores_keep_awake_nudges()
    {
        var f = new IdleFilter();
        Assert.Equal(TimeSpan.Zero, f.Update(1000, 1000, 0));
        // A nudge at 61 000 moves the last-input tick, but it is ours.
        Assert.Equal(TimeSpan.FromSeconds(61), f.Update(62000, 61000, 61000));
        // Real input at 70 000.
        Assert.Equal(TimeSpan.FromSeconds(5), f.Update(75000, 70000, 61000));
    }

    [Fact]
    public void Presentation_probe_is_off_while_a_break_runs()
    {
        Assert.False(CallDetection.ProbePresenting(true, BreakPhase.Running));
        Assert.True(CallDetection.ProbePresenting(true, BreakPhase.Notice));
        Assert.True(CallDetection.ProbePresenting(true, BreakPhase.Waiting));
        Assert.False(CallDetection.ProbePresenting(false, BreakPhase.Waiting));
    }

    [Fact]
    public void Call_detection_reads_usage_records()
    {
        var uses = new[]
        {
            new DeviceUse("C:#Program Files#Zoom#bin#Zoom.exe", 100, 0),
            new DeviceUse("MSTeams_8wekyb3d8bbwe", 100, 200),
            new DeviceUse("C:#Tools#dictate.exe", 100, 0),
        };
        Assert.Equal(["Zoom"], CallDetection.ActiveApps(uses, ["dictate"]));
        Assert.Equal("MSTeams", CallDetection.ShortName("MSTeams_8wekyb3d8bbwe"));
    }

    [Fact]
    public void Overlay_skips_excluded_monitors_and_those_with_call_apps()
    {
        var all = new[]
        {
            new ScreenInfo(@"\\.\DISPLAY1", 0, 0, 1920, 1080, true),
            new ScreenInfo(@"\\.\DISPLAY2", 1920, 0, 1920, 1080, false),
            new ScreenInfo(@"\\.\DISPLAY3", 3840, 0, 1920, 1080, false),
        };
        var s = new BreakSettings { ExcludedMonitors = [@"\\.\display3"] };
        var chosen = OverlayScreens.Choose(all, s, [@"\\.\DISPLAY2"]);
        Assert.Equal([@"\\.\DISPLAY1"], chosen.Select(m => m.DeviceName));
        s.SkipMonitorsWithCallApps = false;
        Assert.Equal(2, OverlayScreens.Choose(all, s, [@"\\.\DISPLAY2"]).Count);
    }

    [Fact]
    public void Skip_policy_asks_for_the_word_after_the_allowance()
    {
        var s = new BreakSettings { SkipsPerDay = 3 };
        Assert.False(SkipPolicy.NeedsTypedConfirmation(s, 2));
        Assert.True(SkipPolicy.NeedsTypedConfirmation(s, 3));
        Assert.True(SkipPolicy.IsConfirmed(" SKIP "));
        Assert.False(SkipPolicy.IsConfirmed("sk"));
    }

    [Fact]
    public void Log_counts_today_only()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dp-breaklog-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "breaks.jsonl");
        try
        {
            var log = new BreakLog(path);
            var now = DateTime.Now;
            log.Add(new BreakLogEntry(now.AddDays(-1), "b", BreakOutcome.Skipped, 0));
            log.Add(new BreakLogEntry(now, "b", BreakOutcome.Skipped, 0));
            log.Add(new BreakLogEntry(now, "b", BreakOutcome.Completed, 8));
            log.Add(new BreakLogEntry(now, "b", BreakOutcome.Postponed, 10));
            var again = new BreakLog(path);
            Assert.Equal(1, again.SkipsToday(now));
            var sum = again.Today(now);
            Assert.Equal(1, sum.Completed);
            Assert.Equal(10, sum.PostponedMinutes);
            Assert.Equal(8, sum.BreakMinutes);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    [Fact]
    public void Fresh_config_has_breaks_off_with_suggestions()
    {
        var s = Defaults.Create();
        Assert.False(s.Breaks.Enabled);
        Assert.NotEmpty(s.Breaks.Rules);
        Assert.Contains(s.Breaks.Exercises, e => e.Id == BreakCatalog.ExLegsUp);
    }

    [Fact]
    public void Locked_screen_freezes_the_timers_and_closes_a_notice()
    {
        var s = new BreakScheduler(Settings(Long()));
        // Notice is shown at 09:48; the screen locks at 09:49 for 5 minutes (shorter than the 8-minute break).
        Run(s, T0, T0.AddMinutes(49));
        Assert.Equal(BreakPhase.Notice, s.Phase);
        var events = new List<BreakEvent>();
        for (var t = T0.AddMinutes(49).AddSeconds(15); t <= T0.AddMinutes(54); t = t.AddSeconds(15))
            events.AddRange(s.Tick(new BreakInputs(t, TimeSpan.Zero, false, Locked: true)));
        Assert.Contains(events, e => e.Kind == BreakEventKind.NoticeClosed);
        Assert.DoesNotContain(events, e => e.Kind == BreakEventKind.Started);
        Assert.Equal(BreakPhase.Waiting, s.Phase);
        // Unlocked: the timer was only delayed by the time locked, so the break is still due about 5 minutes later than planned.
        var after = Run(s, T0.AddMinutes(54).AddSeconds(15), T0.AddMinutes(70));
        var start = after.First(e => e.Kind == BreakEventKind.Started);
        Assert.InRange(start.At, T0.AddMinutes(54), T0.AddMinutes(58));
    }

    [Fact]
    public void Locked_as_long_as_a_break_counts_as_that_break()
    {
        var settings = Settings(Long());
        settings.IdleCountsAsBreak = true;
        var s = new BreakScheduler(settings);
        Run(s, T0, T0.AddMinutes(30));
        for (var t = T0.AddMinutes(30).AddSeconds(15); t <= T0.AddMinutes(40); t = t.AddSeconds(15))
            s.Tick(new BreakInputs(t, TimeSpan.Zero, false, Locked: true));
        var ev = Run(s, T0.AddMinutes(40).AddSeconds(15), T0.AddMinutes(85));
        Assert.DoesNotContain(ev.Where(e => e.At < T0.AddMinutes(85)), e => e.Kind == BreakEventKind.Started && e.At < T0.AddMinutes(88));
    }

    [Fact]
    public void Old_settings_get_animations_and_a_basic_selection()
    {
        var s = new BreakSettings();
        BreakCatalog.Normalize(s);
        s.SeedVersion = 7;
        foreach (var e in s.Exercises) e.Animation = string.Empty;
        s.Rules.Add(new BreakRule { Name = "x", Kind = BreakKind.Break, DurationMinutes = 8, ExerciseIds = [BreakCatalog.ExLegsUp] });
        BreakCatalog.Normalize(s);
        Assert.NotEmpty(s.Exercises.First(e => e.Id == BreakCatalog.ExWalk).Animation);
        Assert.Equal(BreakCatalog.ExWalk, s.Rules.Last().ExerciseIds[0]);
    }

    [Fact]
    public void Forced_test_notice_runs_the_normal_flow_with_its_own_duration()
    {
        var rule = Long();
        var s = new BreakScheduler(Settings(rule));
        Run(s, T0, T0.AddMinutes(1)); // work time has begun
        var now = T0.AddMinutes(1);
        Assert.True(s.ForceNotice(rule, now, TimeSpan.FromSeconds(30)));
        Assert.Equal(BreakPhase.Notice, s.Phase);
        Assert.False(s.ForceNotice(rule, now, TimeSpan.FromSeconds(30))); // busy
        s.TestDuration = TimeSpan.FromMinutes(1);
        var ev = Run(s, now.AddSeconds(15), now.AddMinutes(3));
        var start = ev.First(e => e.Kind == BreakEventKind.Started);
        var end = ev.First(e => e.Kind == BreakEventKind.Ended);
        Assert.Equal(TimeSpan.FromMinutes(1), end.At - start.At);
    }

    [Fact]
    public void Settings_saved_by_2_34_get_the_new_animations()
    {
        var s = new BreakSettings();
        BreakCatalog.Normalize(s);
        s.SeedVersion = 8;
        foreach (var e in s.Exercises.Where(e => e.Id is BreakCatalog.ExStand or BreakCatalog.ExToeHeel)) e.Animation = string.Empty;
        BreakCatalog.Normalize(s);
        Assert.Equal(FigureAnimations.StandTall, s.Exercises.First(e => e.Id == BreakCatalog.ExStand).Animation);
        Assert.Equal(FigureAnimations.ToeHeel, s.Exercises.First(e => e.Id == BreakCatalog.ExToeHeel).Animation);
    }
}
