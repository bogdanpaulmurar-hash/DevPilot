using DevPilot.Core.Rehab;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class RehabProgramTests
{
    private static BreakSettings Make()
    {
        var s = new BreakSettings();
        s.Rehab.DeskPool = ["rehab-a", "rehab-b", "rehab-c", "rehab-d"];
        foreach (var id in s.Rehab.DeskPool) s.Exercises.Add(new BreakExercise { Id = id, Name = id });
        return s;
    }

    [Fact]
    public void Preset_uses_the_intervals_and_skips_switched_off_exercises()
    {
        var s = Make();
        s.Rehab.PostureEveryMinutes = 30;
        s.Rehab.ExerciseEveryMinutes = 50;
        s.Exercises.First(e => e.Id == "rehab-a").Enabled = false;
        var preset = RehabSheet.RebuildPreset(s);
        Assert.Equal(30, preset.Rules[0].EveryMinutes);
        Assert.Equal(50, preset.Rules[1].EveryMinutes);
        Assert.Equal(["rehab-b", "rehab-c", "rehab-d"], preset.Rules[1].ExerciseIds);
        Assert.Single(s.Presets);
        RehabSheet.RebuildPreset(s);
        Assert.Single(s.Presets);
    }

    [Fact]
    public void Rotation_runs_over_the_active_pool_only()
    {
        var s = Make();
        s.Exercises.First(e => e.Id == "rehab-c").Enabled = false;
        var rule = new BreakRule { ExerciseIds = ["rehab-a", "rehab-b"] };
        Assert.True(RehabRotation.Rotate(rule, s.Rehab, RehabSheet.ActivePool(s)));
        Assert.Equal(["rehab-d", "rehab-a"], rule.ExerciseIds);
    }
}

public class RehabDuplicateTests
{
    [Fact]
    public void General_exercise_with_the_same_animation_as_a_sheet_one_is_reported()
    {
        var s = new BreakSettings();
        s.Exercises.Add(new BreakExercise { Id = "rehab-x", Name = "X", Animation = "anim1" });
        s.Exercises.Add(new BreakExercise { Id = "gen-1", Name = "G1", Animation = "anim1" });
        s.Exercises.Add(new BreakExercise { Id = "gen-2", Name = "G2", Animation = "other" });
        s.Exercises.Add(new BreakExercise { Id = "gen-3", Name = "G3", Animation = "anim1", Enabled = false });
        Assert.Equal(["gen-1"], DevPilot.Core.Rehab.RehabSheet.GeneralDuplicates(s).Select(e => e.Id));
    }
}
