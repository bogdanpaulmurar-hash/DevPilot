using DevPilot.Core.Breaks;
using DevPilot.Core.Rehab;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class RehabRotationTests
{
    private static readonly string[] Pool = ["rehab-a", "rehab-b", "rehab-c", "rehab-d", "rehab-e"];

    [Fact]
    public void Next_moves_on_after_the_last_exercise_and_wraps_round()
    {
        Assert.Equal(["rehab-a", "rehab-b", "rehab-c"], RehabRotation.Next(Pool, [], 3));
        Assert.Equal(["rehab-d", "rehab-e", "rehab-a"], RehabRotation.Next(Pool, ["rehab-a", "rehab-b", "rehab-c"], 3));
        Assert.Equal(["rehab-b", "rehab-c", "rehab-d"], RehabRotation.Next(Pool, ["rehab-d", "rehab-e", "rehab-a"], 3));
    }

    [Fact]
    public void Next_ignores_ids_that_left_the_pool_and_caps_the_count()
    {
        Assert.Equal(["rehab-a", "rehab-b"], RehabRotation.Next(["rehab-a", "rehab-b"], ["gone"], 5));
        Assert.Empty(RehabRotation.Next([], ["x"], 3));
    }

    [Fact]
    public void Only_a_rule_of_pool_exercises_rotates_and_only_when_the_pool_is_bigger()
    {
        var rehab = new RehabSettings { DeskPool = [.. Pool] };
        var rule = new BreakRule { ExerciseIds = ["rehab-a", "rehab-b", "rehab-c"] };
        Assert.True(RehabRotation.Rotate(rule, rehab));
        Assert.Equal(["rehab-d", "rehab-e", "rehab-a"], rule.ExerciseIds);

        var mixed = new BreakRule { ExerciseIds = ["rehab-a", "mine"] };
        Assert.False(RehabRotation.Rotate(mixed, rehab));
        var all = new BreakRule { ExerciseIds = [.. Pool] };
        Assert.False(RehabRotation.Rotate(all, rehab));
        Assert.False(RehabRotation.Rotate(new BreakRule(), rehab));
    }

    [Fact]
    public void Apply_builds_the_pool_package_first_and_desk_before_home()
    {
        const string json = """
            {"exercitii":[
              {"cod":"x1","nume_video":"Added in app","descriere":"s","context":"birou","activ":"da","validat_kineto":"nu"},
              {"cod":"k1","nume_video":"Kineto 1","descriere":"s","context":"scaun","activ":"da","validat_kineto":"da"},
              {"cod":"f1","nume_video":"Floor","descriere":"s","context":"pat","activ":"da","validat_kineto":"da"},
              {"cod":"k2","nume_video":"Kineto 2","descriere":"s","context":"birou","activ":"da","validat_kineto":"da"},
              {"cod":"k3","nume_video":"Kineto 3","descriere":"s","context":"birou","activ":"da","validat_kineto":"da"}
            ]}
            """;
        var s = new BreakSettings();
        RehabSheet.Apply(s, RehabSheet.ParseExercises(json));
        Assert.Equal(["rehab-k1", "rehab-k2", "rehab-k3", "rehab-f1", "rehab-x1"], s.Rehab.DeskPool);
        var rule = s.Presets.Single(p => p.Id == RehabSheet.PresetId).Rules.Single(r => r.Kind == BreakKind.Exercise);
        Assert.Equal(["rehab-k1", "rehab-k2", "rehab-k3"], rule.ExerciseIds);
    }

    [Fact]
    public void Home_exercises_can_be_left_out_of_the_pool()
    {
        const string json = """
            {"exercitii":[
              {"cod":"k1","nume_video":"Desk","descriere":"s","context":"birou","activ":"da","validat_kineto":"da"},
              {"cod":"f1","nume_video":"Floor","descriere":"s","context":"pat","activ":"da","validat_kineto":"da"}
            ]}
            """;
        var s = new BreakSettings();
        s.Rehab.IncludeHomeExercises = false;
        RehabSheet.Apply(s, RehabSheet.ParseExercises(json));
        Assert.Equal(["rehab-k1"], s.Rehab.DeskPool);
    }
}
