using DevPilot.Core.Breaks;
using Xunit;

namespace DevPilot.Tests;

public class PainLogTests
{
    private static PainLog NewLog() =>
        new(Path.Combine(Path.GetTempPath(), "devpilot-pain-" + Guid.NewGuid().ToString("N"), "pain.jsonl"));

    [Fact]
    public void Scores_are_clamped_and_grouped_by_day()
    {
        var log = NewLog();
        var now = new DateTime(2026, 12, 5, 12, 0, 0);
        log.Add(4, now.AddHours(-3));
        log.Add(8, now.AddHours(-2));
        log.Add(99, now.AddDays(-1));
        var days = log.Recent(now, 7);
        Assert.Equal(2, days.Count);
        var today = days.Single(d => d.Day == DateOnly.FromDateTime(now));
        Assert.Equal(2, today.Count);
        Assert.Equal(6.0, today.Average);
        Assert.Equal(8, today.Max);
        Assert.Equal(10, days.Single(d => d.Day != today.Day).Max);
    }

    [Fact]
    public void Describe_follows_the_language()
    {
        var d = new PainDay(new DateOnly(2026, 12, 5), 2, 6.0, 8);
        Assert.NotEqual(PainLog.Describe(d, "en"), PainLog.Describe(d, "ro"));
    }

    [Fact]
    public void Empty_log_has_no_days()
    {
        Assert.Empty(NewLog().Recent(DateTime.Now, 7));
    }
}
