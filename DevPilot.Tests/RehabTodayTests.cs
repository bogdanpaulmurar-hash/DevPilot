using DevPilot.Core.Rehab;
using Xunit;

namespace DevPilot.Tests;

public class RehabTodayTests
{
    private static readonly DateOnly Day = new(2026, 12, 23);

    private static string Journal(params string[][] rows) =>
        "{\"rows\":[" + string.Join(",", rows.Select(r => "[\"2026-12-23T08:00:00\",\"2026-12-23\",\"08:00\",\"phone\",\"" + r[0] + "\",\"\",\"" + r[1] + "\",\"" + r[2] + "\"]")) + "]}";

    [Fact]
    public void Exercise_states_follow_the_last_row_of_the_day()
    {
        var json = Journal(["skip", "a", "motiv: nefacut"], ["exercitiu", "a", "facut complet"], ["exercitiu", "b", "facut partial"], ["exercitiu", "c", "seria 1"], ["skip", "d", "motiv: x"]);
        var s = RehabToday.ExerciseStates(json, Day);
        Assert.Equal(TodayState.Done, s["a"]);
        Assert.Equal(TodayState.Partial, s["b"]);
        Assert.False(s.ContainsKey("c"));
        Assert.Equal(TodayState.Skipped, s["d"]);
    }

    [Fact]
    public void Build_lists_medicine_doses_and_package_with_their_state()
    {
        var meds = RehabMeds.Parse("{\"meds\":[{\"nume\":\"M1\",\"moment\":\"dimineata+seara\"},{\"nume\":\"M2\",\"la_nevoie\":\"da\"},{\"nume\":\"Old\",\"moment\":\"seara\",\"pana_la\":\"2026-01-01\"}]}");
        var ex = new[] { new RehabExercise("a", "A", "", "birou", true, ""), new RehabExercise("z", "Z", "", "birou", false, "") };
        var items = RehabToday.Build(ex, meds, Journal(["medicament", "M1", "luat"], ["exercitiu", "a", "bifat manual"]), Day);
        Assert.Equal(["M1", "M1 (seara)", "M2", "a"], items.Select(i => i.Key));
        Assert.Equal(TodayState.Done, items[0].State);
        Assert.Equal(TodayState.Open, items[1].State);
        Assert.Equal(TodayState.Done, items[3].State);
        Assert.DoesNotContain(items, i => i.Key == "Old" || i.Key == "z");
    }
}
