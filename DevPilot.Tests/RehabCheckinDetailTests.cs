using DevPilot.Core.Rehab;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class RehabCheckinDetailTests
{
    [Fact]
    public void Zone_and_numbness_text_matches_the_phone_format()
    {
        Assert.Equal("zone durere: 4 centru lombar / sacru, 5 fesă stângă", RehabBody.PainSummary([5, 4]));
        Assert.Equal("zone durere: nespecificat", RehabBody.PainSummary([]));
        Assert.Equal("stânga; zone: nespecificat; nivel 5/10", RehabBody.NumbnessSummary(RehabBody.Left, 5));
        Assert.Equal("nespecificat; zone: nespecificat; nivel 3/10", RehabBody.NumbnessSummary(null, 3));
        Assert.Equal(20, RehabBody.PainZones.Count);
        Assert.Equal(20, RehabBody.PainZones.Select(z => z.Id).Distinct().Count());
    }

    [Fact]
    public void Zone_labels_follow_the_screen_language_but_the_journal_keeps_the_phone_text()
    {
        var z = RehabBody.PainZones.Single(x => x.Id == 5);
        Assert.Equal("fesă stângă", z.Label("ro"));
        Assert.Equal("buttock, left", z.Label("en"));
        Assert.Equal("buttock, left", z.Label(null));
        Assert.All(RehabBody.PainZones, x => Assert.NotEmpty(x.English));
        Assert.Contains("5 fesă stângă", RehabBody.PainSummary([5]));
    }

    [Fact]
    public void The_comment_lists_medicines_by_name_then_zones_numbness_steps_and_note()
    {
        var a = new CheckinAnswer(4, "Bine", null, "4 200", "ok", null, null, ["Med A", "Med B (seara)"], [4, 5], 5, RehabBody.Right);
        Assert.Equal("simt: Bine; meds: Med A, Med B (seara); zone durere: 4 centru lombar / sacru, 5 fesă stângă; amorteala: dreapta; zone: nespecificat; nivel 5/10; pasi: 4200; nota: ok",
            RehabSheet.CheckinComment(a, true));
        Assert.Equal("simt: -; meds: -", RehabSheet.CheckinComment(new CheckinAnswer(0, "", null, "", "", null, null, []), false));
    }

    private const string Plan = """
        {"meds":[
          {"nume":"Morning med","moment":"dimineață","in_checkin":"da","pana_la":""},
          {"nume":"Twice","moment":"dimineata + seara","in_checkin":"da"},
          {"nume":"Evening only","moment":"seară","in_checkin":"da"},
          {"nume":"Hidden","moment":"dimineata","in_checkin":"nu"},
          {"nume":"Ended","moment":"dimineata","in_checkin":"da","pana_la":"2020-01-01"},
          {"nume":"As needed","moment":"la nevoie","la_nevoie":"da"}
        ]}
        """;

    [Fact]
    public void Medicines_for_a_check_in_follow_the_phone_rules()
    {
        var meds = RehabMeds.Parse(Plan);
        var today = new DateOnly(2026, 12, 23);
        Assert.Equal(["Morning med", "Twice"], RehabMeds.ForCheckin(meds, false, today, new HashSet<string>()));
        Assert.Equal(["Twice (seara)", "Evening only"], RehabMeds.ForCheckin(meds, true, today, new HashSet<string>()));
        Assert.Equal(["Twice"], RehabMeds.ForCheckin(meds, false, today, new HashSet<string> { "Morning med" }));
    }

    [Fact]
    public void Medicines_already_taken_today_are_read_from_the_journal()
    {
        const string rows = """{"rows":[["1","2026-12-23","08:00","telefon","medicament","","Morning med","luat"],["2","2026-12-22","08:00","telefon","medicament","","Old","luat"],["3","2026-12-23","09:00","telefon","durere","","4","x"]]}""";
        var taken = RehabJournal.MedsTaken(rows, new DateOnly(2026, 12, 23));
        Assert.Equal(["Morning med"], taken.ToList());
        Assert.Empty(RehabJournal.MedsTaken("nope", new DateOnly(2026, 12, 23)));
    }

    [Fact]
    public void The_detailed_check_in_queues_the_phone_rows()
    {
        var dir = Path.Combine(Path.GetTempPath(), "devpilot-rehab-" + Guid.NewGuid());
        try
        {
            var svc = new RehabService(new NullGateway(), Path.Combine(dir, "out.jsonl"));
            var s = new BreakSettings { Rehab = new RehabSettings { Enabled = true } };
            var a = new CheckinAnswer(4, "Bine", null, "4200", "", null, null, ["Med A"], [4], 5, RehabBody.Left);
            svc.QueueCheckin(s, "2026-12-23|checkin_seara", true, a, new DateTime(2026, 12, 23, 21, 0, 0));
            // check-in row + 1 medicine + zones pain row + numbness + steps
            Assert.Equal(5, svc.Waiting);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    private sealed class NullGateway : IRehabGateway
    {
        public bool Configured => true;
        public bool HasSecret => true;
        public void SaveSecret(string secret) { }
        public string Post(string entryJson) => "ok";
        public string? Get(string query) => null;
    }
}
