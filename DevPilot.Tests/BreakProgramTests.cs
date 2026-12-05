using DevPilot.Core.Breaks;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class BreakProgramTests
{
    private static readonly DateTime T0 = new(2026, 12, 7, 9, 0, 0); // Monday

    [Fact]
    public void Every_animation_is_finite_and_loops()
    {
        Assert.NotEmpty(FigureAnimations.All);
        Assert.Equal(FigureAnimations.All.Count, FigureAnimations.All.Select(a => a.Id).Distinct().Count());
        foreach (var a in FigureAnimations.All)
        {
            Assert.True(a.Duration > 0, a.Id);
            for (double t = 0; t <= a.Duration * 2; t += 0.25)
            {
                var f = FigureMath.Compute(a, FigureMath.Sample(a, t));
                Assert.All(f.Lines.SelectMany(l => l), p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y), a.Id));
            }
            // looping: the last key equals the first, so there is no jump
            var first = a.Keys[0].Pose.V;
            var last = a.Keys[^1].Pose.V;
            for (int i = 0; i < first.Length; i++) Assert.Equal(first[i], last[i], 3);
        }
    }

    [Fact]
    public void Builtin_exercises_point_at_existing_animations()
    {
        foreach (var e in BreakCatalog.SuggestedExercises().Where(e => e.Animation.Length > 0))
            Assert.NotNull(FigureAnimations.Find(e.Animation));
    }

    [Fact]
    public void Plan_repeats_sets_with_rests_and_auto_duration_follows_them()
    {
        var ex = new BreakExercise { Id = "e", Name = "Raise", DurationSeconds = 60, Sets = 2, RestSeconds = 20 };
        var rule = new BreakRule { Id = "r", Name = "S", EveryMinutes = 60, DurationMinutes = 1, AutoDuration = true, ExerciseIds = ["e"] };
        var steps = BreakPlan.Build(rule, [ex]);
        Assert.Equal(3, steps.Count);
        Assert.False(steps[0].IsRest);
        Assert.True(steps[1].IsRest);
        Assert.Equal("Set 1 of 2", steps[0].SetLabel);
        Assert.Equal(TimeSpan.FromSeconds(140), BreakPlan.DurationOf(rule, [ex]));
        Assert.Equal("Seria 2 din 2", BreakPlan.Build(rule, [ex], "ro")[2].SetLabel);
        Assert.Equal("Odihnă", BreakPlan.Build(rule, [ex], "ro")[1].Title);
    }

    [Fact]
    public void Sets_never_run_past_the_longest_allowed_set()
    {
        var s = new BreakSettings { MaxSetMinutes = 5 };
        s.Exercises.Add(new BreakExercise { Id = "x", Name = "Long", DurationSeconds = 3000, Sets = 50, RestSeconds = 900 });
        BreakCatalog.Normalize(s);
        var x = s.Exercises.First(e => e.Id == "x");
        Assert.Equal(300, x.DurationSeconds);
        Assert.Equal(10, x.Sets);
        Assert.Equal(300, x.RestSeconds);
    }

    [Fact]
    public void My_program_has_posture_and_an_hourly_session_with_two_sets()
    {
        var mine = BreakCatalog.BuiltInPresets().First(p => p.Id == BreakCatalog.PresetMine);
        Assert.Contains(mine.Rules, r => r.EveryMinutes == 25 && r.Kind == BreakKind.Posture);
        var session = Assert.Single(mine.Rules, r => r.EveryMinutes == 60);
        Assert.True(session.AutoDuration);
        Assert.Equal(2, BreakCatalog.SuggestedExercises().First(e => e.Id == BreakCatalog.ExHeelBall).Sets);
    }

    private static BreakSettings Program()
    {
        var s = new BreakSettings { Enabled = true, WorkFrom = "08:00", WorkTo = "18:00", NoticeMinutes = 1, SeedVersion = BreakCatalog.CurrentSeed };
        s.Rules.Add(new BreakRule { Id = "p", Name = "Posture", Kind = BreakKind.Posture, EveryMinutes = 25, DurationMinutes = 1 });
        BreakCatalog.Normalize(s);
        return s;
    }

    private static List<BreakEvent> Run(BreakScheduler s, DateTime from, DateTime to)
    {
        var all = new List<BreakEvent>();
        for (var t = from; t <= to; t = t.AddSeconds(15)) all.AddRange(s.Tick(new BreakInputs(t, TimeSpan.Zero, false)));
        return all;
    }

    [Fact]
    public void Changing_the_interval_replans_the_next_reminder()
    {
        var settings = Program();
        var sch = new BreakScheduler(settings);
        Run(sch, T0, T0.AddMinutes(10));
        settings.Rules[0].EveryMinutes = 15;
        var events = Run(sch, T0.AddMinutes(10).AddSeconds(15), T0.AddMinutes(40));
        var first = events.First(e => e.Kind == BreakEventKind.Notice);
        Assert.True(first.At < T0.AddMinutes(20), $"notice at {first.At:HH:mm:ss}");
    }

    [Fact]
    public void ResetAll_starts_the_program_again_from_now()
    {
        var sch = new BreakScheduler(Program());
        Run(sch, T0, T0.AddMinutes(20));
        var now = T0.AddMinutes(20);
        sch.ResetAll(now);
        var events = Run(sch, now.AddSeconds(15), now.AddMinutes(30));
        var first = events.First(e => e.Kind == BreakEventKind.Notice);
        Assert.True(first.At >= now.AddMinutes(20), $"notice at {first.At:HH:mm:ss}");
    }

    [Fact]
    public void Quiet_period_holds_reminders_back_and_restarts_timers_after_it()
    {
        var settings = Program();
        settings.QuietPeriods.Add(new QuietPeriod { Name = "Lunch", From = "09:10", To = "09:40" });
        var sch = new BreakScheduler(settings);
        var events = Run(sch, T0, T0.AddHours(2));
        Assert.DoesNotContain(events.Where(e => e.Kind == BreakEventKind.Notice), e => e.At > T0.AddMinutes(10) && e.At < T0.AddMinutes(40));
        Assert.Contains(events, e => e.Kind == BreakEventKind.Notice && e.At > T0.AddMinutes(40));
    }

    [Fact]
    public void A_calendar_meeting_defers_the_break_until_it_ends_without_a_postpone_cap()
    {
        var sch = new BreakScheduler(Program());
        var meetingEnd = T0.AddMinutes(45);
        sch.CalendarBlock = (_, _) => meetingEnd;
        var events = Run(sch, T0, T0.AddMinutes(44));
        Assert.DoesNotContain(events, e => e.Kind == BreakEventKind.Started);
        Assert.Contains(events, e => e.Kind == BreakEventKind.Deferred);
    }

    [Fact]
    public void Migration_adds_new_exercises_and_teams_without_touching_edits()
    {
        var s = new BreakSettings { SeedVersion = 1 };
        s.Exercises.Add(new BreakExercise { Id = BreakCatalog.ExWalk, Name = "Walk", Steps = "mine", DurationSeconds = 100 });
        BreakCatalog.Normalize(s);
        Assert.Equal(BreakCatalog.CurrentSeed, s.SeedVersion);
        Assert.Contains(s.Exercises, e => e.Id == BreakCatalog.ExHeelBall);
        Assert.Equal("mine", s.Exercises.First(e => e.Id == BreakCatalog.ExWalk).Steps);
        Assert.Contains(s.PauseApps, a => a.ProcessName == "ms-teams");
    }
}
