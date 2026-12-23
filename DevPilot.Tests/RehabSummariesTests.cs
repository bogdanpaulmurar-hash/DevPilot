using DevPilot.Core.Rehab;
using Xunit;

namespace DevPilot.Tests;

public class RehabSummariesTests
{
    [Fact]
    public void Parse_returns_newest_first_and_tells_weekly_from_daily()
    {
        var json = "{\"ok\":true,\"rezumat\":[{\"data\":\"2026-12-21 20:00\",\"text\":\"a\"},{\"data\":\"SĂPT 2026-12-20\",\"text\":\"w\"},{\"data\":\"2026-12-22\",\"text\":\"\"},{\"data\":\"2026-12-23\",\"text\":\"b\"}]}";
        var list = RehabSummaries.Parse(json);
        Assert.Equal(["b", "w", "a"], list.Select(s => s.Text));
        Assert.True(list[1].Weekly);
        Assert.Equal("Week until 2026-12-20", list[1].Title);
        Assert.Equal("2026-12-21", list[2].Title);
        Assert.Empty(RehabSummaries.Parse("not json"));
    }

    [Fact]
    public void Requests_use_the_phone_apps_wording()
    {
        var weekly = RehabSummaries.RequestJson(true, "laptop", new DateTime(2026, 12, 23, 9, 5, 0));
        Assert.Contains("\"tip\":\"cerere_rezumat\"", weekly.Replace(" ", ""));
        Assert.Contains("saptamanal, cerut la 09:05", weekly);
        var ex = RehabSummaries.NewExerciseJson(" Name ", " how ", ["pat", "birou"]);
        Assert.Contains("\"action\":\"add_exercise\"", ex);
        Assert.Contains("\"context\":\"pat, birou\"", ex);
    }
}
