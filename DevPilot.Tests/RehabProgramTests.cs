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
