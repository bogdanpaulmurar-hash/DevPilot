using DevPilot.Core.Rehab;
using Xunit;

namespace DevPilot.Tests;

public class RehabJournalTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 20, 0, 0);

    private const string Json = """
    {"rows":[
      ["1","2026-12-23","09:00","laptop","checkin_dimineata","2026-12-23|checkin_dimineata","4","simt: Bine"],
      ["2","2026-12-23","11:00","telefon","durere","","6","nota"],
      ["3","2026-12-23","12:00","laptop","exercitiu","","A1","pauza"],
      ["4","2026-12-23","12:30","telefon","exercitiu","","A1","seria 2"],
      ["5","2026-12-23","13:00","laptop","skip","","B2","motiv"],
      ["6","2026-12-23","14:00","telefon","medicament","","m1","luat"],
      ["7","2026-12-22","21:00","telefon","pasi","","4200","la check-in"],
      ["8","2026-12-10","21:00","telefon","durere","","9","vechi"],
      ["9","2026-12-23","15:00","laptop","locatie","","birou","pauze: devpilot"]
    ]}
    """;

    [Fact]
    public void Days_are_summarised_newest_first_and_old_rows_are_left_out()
    {
        var days = RehabJournal.ParseDays(Json, Now, 7);
        Assert.Equal(2, days.Count);
        var today = days[0];
        Assert.Equal(new DateOnly(2026, 12, 23), today.Day);
        Assert.Equal([4, 6], today.Pains);
        Assert.Equal(5, today.AveragePain);
        Assert.Equal(6, today.MaxPain);
        Assert.Equal(1, today.Exercises);
        Assert.Equal(1, today.Skips);
        Assert.Equal(1, today.Meds);
        Assert.Equal("4200", days[1].Steps);
    }

    [Fact]
    public void Describe_names_only_what_was_recorded()
    {
        var today = RehabJournal.ParseDays(Json, Now, 7)[0];
        Assert.Equal("Wed 23 Dec: pain 5 (highest 6) · 1 exercise · 1 skipped · 1 medicine", RehabJournal.Describe(today));
        Assert.Contains("nothing recorded", RehabJournal.Describe(new RehabDay(new DateOnly(2026, 12, 1), [], 0, 0, 0, string.Empty)));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("{\"rows\":5}")]
    public void Bad_input_gives_no_days(string json) => Assert.Empty(RehabJournal.ParseDays(json, Now, 7));
}
