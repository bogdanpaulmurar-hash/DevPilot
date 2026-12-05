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

    [Fact]
    public void A_switched_off_exercise_is_left_out_of_the_plan_and_the_duration()
    {
        var a = new BreakExercise { Id = "a", Name = "A", DurationSeconds = 60 };
        var b = new BreakExercise { Id = "b", Name = "B", DurationSeconds = 60, Enabled = false };
        var rule = new BreakRule { Id = "r", Name = "R", DurationMinutes = 5, AutoDuration = true, ExerciseIds = ["a", "b"] };
        var steps = BreakPlan.Build(rule, [a, b]);
        Assert.DoesNotContain(steps, st => st.Exercise?.Id == "b");
        Assert.Equal(TimeSpan.FromSeconds(60), BreakPlan.DurationOf(rule, [a, b]));
        Assert.Equal("b", rule.ExerciseIds[1]); // the tick stays, so switching it on again restores it
    }

    [Fact]
    public void Exercises_that_bend_the_spine_one_way_ship_switched_off_and_warn()
    {
        var all = BreakCatalog.SuggestedExercises();
        var directional = all.Where(e => e.Direction is BreakCatalog.DirExtension or BreakCatalog.DirFlexion).ToList();
        Assert.NotEmpty(directional);
        Assert.All(directional, e =>
        {
            Assert.False(e.Enabled, e.Id);
            Assert.StartsWith(BreakCatalog.DirectionalWarning, e.Steps);
        });
        Assert.All(all.Where(e => e.Direction == BreakCatalog.DirNeutral), e => Assert.True(e.Enabled, e.Id));
        // none of the default programs uses a directional exercise
        var inPrograms = BreakCatalog.BuiltInPresets().SelectMany(p => p.Rules).SelectMany(r => r.ExerciseIds).ToHashSet();
        Assert.Empty(directional.Where(e => inPrograms.Contains(e.Id)));
    }

    [Fact]
    public void New_exercises_are_added_by_migration_and_translate()
    {
        var s = new BreakSettings { SeedVersion = 2 };
        BreakCatalog.Normalize(s);
        Assert.Contains(s.Exercises, e => e.Id == BreakCatalog.ExBirdDog && e.Enabled);
        Assert.False(s.Exercises.First(e => e.Id == BreakCatalog.ExProne).Enabled);
        s.Language = "ro";
        BreakTranslations.Apply(s);
        Assert.StartsWith("Doar dacă kinetoterapeutul", s.Exercises.First(e => e.Id == BreakCatalog.ExProne).Steps);
        Assert.Equal("Patrupedie: braț și picior opuse", s.Exercises.First(e => e.Id == BreakCatalog.ExBirdDog).Name);
    }

    [Fact]
    public void Users_on_the_previous_seed_get_the_home_exercises_and_the_bridge_text_once()
    {
        var s = new BreakSettings { SeedVersion = 4 };
        s.Exercises.Add(new BreakExercise { Id = BreakCatalog.ExBridge, Name = "Pelvic lift", Steps = BreakCatalog.BridgeStepsV1 });
        s.Exercises.Add(new BreakExercise { Id = BreakCatalog.ExHeelBall, Name = "Mine", Steps = "own" });
        BreakCatalog.Normalize(s);
        Assert.Contains(s.Exercises, e => e.Id == BreakCatalog.ExPeanutPull && e.Enabled);
        Assert.Equal(BreakCatalog.BridgeSteps, s.Exercises.First(e => e.Id == BreakCatalog.ExBridge).Steps);
        Assert.Equal("own", s.Exercises.First(e => e.Id == BreakCatalog.ExHeelBall).Steps);
        Assert.Contains(BreakCatalog.BuiltInPresets(), p => p.Id == BreakCatalog.PresetHome);
    }

    [Fact]
    public void Old_home_exercise_texts_are_updated_only_when_unedited()
    {
        var s = new BreakSettings();
        BreakCatalog.Normalize(s);
        s.SeedVersion = 5;
        s.Exercises.First(e => e.Id == BreakCatalog.ExStrapRaise).Steps = BreakCatalog.StrapRaiseStepsV1;
        s.Exercises.First(e => e.Id == BreakCatalog.ExLegCross).Steps = "my own steps";
        s.Exercises.RemoveAll(e => e.Id == BreakCatalog.ExClamshell);
        BreakCatalog.Normalize(s);
        Assert.Equal(BreakCatalog.StrapRaiseSteps, s.Exercises.First(e => e.Id == BreakCatalog.ExStrapRaise).Steps);
        Assert.Equal("my own steps", s.Exercises.First(e => e.Id == BreakCatalog.ExLegCross).Steps);
        Assert.Contains(s.Exercises, e => e.Id == BreakCatalog.ExClamshell);
    }
}
