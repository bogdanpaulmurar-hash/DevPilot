using DevPilot.Core.Rehab;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class RehabCheckinTests
{
    private static readonly RehabSettings S = new();
    private static DateTime At(int h, int m = 0) => new(2026, 12, 14, h, m, 0);

    [Fact]
    public void Nothing_is_due_before_the_morning_time()
    {
        Assert.Null(RehabCheckins.Due(At(8, 59), S, _ => false));
    }

    [Fact]
    public void The_morning_slot_is_due_from_09_until_the_evening_time()
    {
        var d = RehabCheckins.Due(At(9), S, _ => false);
        Assert.Equal(("2026-12-14|checkin_dimineata", false), d);
        Assert.Equal(("2026-12-14|checkin_dimineata", false), RehabCheckins.Due(At(20, 59), S, _ => false));
    }

    [Fact]
    public void From_the_evening_time_the_evening_slot_replaces_the_morning_one()
    {
        var d = RehabCheckins.Due(At(21), S, _ => false);
        Assert.Equal(("2026-12-14|checkin_seara", true), d);
        // an unanswered morning slot is not asked again in the evening
        Assert.Null(RehabCheckins.Due(At(21, 30), S, slot => slot.EndsWith("checkin_seara")));
    }

    [Fact]
    public void A_slot_answered_anywhere_is_no_longer_due()
    {
        Assert.Null(RehabCheckins.Due(At(10), S, slot => slot == "2026-12-14|checkin_dimineata"));
    }

    [Fact]
    public void Wrong_times_fall_back_to_the_defaults()
    {
        var s = new RehabSettings { MorningTime = "nonsense", EveningTime = "" };
        Assert.Null(RehabCheckins.Due(At(8), s, _ => false));
        Assert.NotNull(RehabCheckins.Due(At(9), s, _ => false));
    }

    [Fact]
    public void An_unanswered_check_comes_back_after_the_repeat_time_only()
    {
        Assert.True(RehabCheckins.ShouldShow(At(9), null, 15));
        Assert.False(RehabCheckins.ShouldShow(At(9, 14), At(9), 15));
        Assert.True(RehabCheckins.ShouldShow(At(9, 15), At(9), 15));
    }

    [Fact]
    public void The_snooze_choices_are_5_15_30_and_60_minutes()
    {
        Assert.Equal([5, 15, 30, 60], RehabCheckins.SnoozeMinutes);
        // a 60 minute snooze keeps the card away for an hour, then it may show again
        Assert.False(RehabCheckins.ShouldShow(At(10, 59), At(10), 60));
        Assert.True(RehabCheckins.ShouldShow(At(11), At(10), 60));
    }

    [Fact]
    public void The_comment_matches_the_phone_format_and_steps_only_in_the_evening()
    {
        var a = new CheckinAnswer(3, "Bine", true, "6 855 pași", "ok; bine");
        Assert.Equal("simt: Bine; meds: da; nota: ok, bine", RehabSheet.CheckinComment(a, false));
        Assert.Equal("simt: Bine; meds: da; pasi: 6855; nota: ok, bine", RehabSheet.CheckinComment(a, true));
        Assert.Equal("simt: -; meds: -", RehabSheet.CheckinComment(new CheckinAnswer(0, "", null, "", ""), false));
    }

    [Fact]
    public void Answered_slots_are_read_from_the_sheet_reply()
    {
        Assert.Equal(["2026-12-14|checkin_dimineata"], RehabSheet.ParseAnswered("{\"ok\":true,\"answered\":[\"2026-12-14|checkin_dimineata\",\"\"]}"));
        Assert.Empty(RehabSheet.ParseAnswered("nope"));
    }

    [Fact]
    public void Queuing_a_check_in_marks_the_slot_answered_and_survives_a_restart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "devpilot-checkin-" + Guid.NewGuid());
        try
        {
            var gw = new SentGateway();
            var s = new BreakSettings { Rehab = new RehabSettings { Enabled = true, DeviceName = "laptop" } };
            var svc = new RehabService(gw, Path.Combine(dir, "out.jsonl"), Path.Combine(dir, "answered.txt"));
            var slot = RehabCheckins.Slot(At(9), false);
            Assert.False(svc.IsAnswered(slot));
            svc.QueueCheckin(s, slot, false, new CheckinAnswer(2, "Bine", false, "", ""), At(9, 5));
            Assert.True(svc.IsAnswered(slot));
            Assert.Equal(0, svc.Flush());
            var row = Assert.Single(gw.Sent);
            Assert.Contains("\"tip\":\"checkin_dimineata\"", row);
            Assert.Contains("\"slot\":\"2026-12-14|checkin_dimineata\"", row);
            Assert.Contains("\"valoare\":\"2\"", row);
            Assert.Contains("\"device\":\"laptop\"", row);
            Assert.DoesNotContain("secret", row);
            var again = new RehabService(gw, Path.Combine(dir, "out.jsonl"), Path.Combine(dir, "answered.txt"));
            Assert.True(again.IsAnswered(slot));
            again.MarkAnswered("2026-12-14|checkin_seara");
            Assert.True(again.IsAnswered("2026-12-14|checkin_seara"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void DayMode_takes_the_newest_choice_of_today()
    {
        var json = "{\"ok\":true,\"rows\":[" +
            "[\"a\",\"2026-12-15\",\"09:01\",\"telefon\",\"locatie\",\"\",\"birou\",\"pauze: telefon\",\"\"]," +
            "[\"b\",\"2026-12-14\",\"09:01\",\"laptop\",\"locatie\",\"\",\"acasa\",\"pauze: fara\",\"\"]," +
            "[\"c\",\"2026-12-15\",\"09:20\",\"laptop\",\"locatie\",\"\",\"birou\",\"pauze: devpilot\",\"\"]]}";
        var m = DayMode.Parse(json, new DateTime(2026, 12, 15));
        Assert.Equal(new DayMode("birou", "devpilot"), m);
        Assert.True(m!.LaptopBreaks);
        Assert.False(new DayMode("birou", "telefon").LaptopBreaks);
        Assert.False(new DayMode("acasa", "fara").LaptopBreaks);
        Assert.True(new DayMode("munca_acasa", "devpilot").LaptopBreaks);
        Assert.Null(DayMode.Parse(json, new DateTime(2026, 12, 16)));
        Assert.Null(DayMode.Parse("nope", new DateTime(2026, 12, 15)));
    }

    [Fact]
    public void Morning_checkin_also_writes_the_work_place()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dp-daymode-" + Guid.NewGuid().ToString("N"));
        try
        {
            var gw = new SentGateway();
            var svc = new RehabService(gw, Path.Combine(dir, "out.jsonl"));
            var s = new BreakSettings();
            svc.QueueCheckin(s, "2026-12-15|checkin_dimineata", false, new CheckinAnswer(1, "Bine", true, "", "", "birou", "devpilot"), new DateTime(2026, 12, 15, 9, 0, 0));
            svc.Flush();
            Assert.Equal(2, gw.Sent.Count);
            Assert.Contains("\"tip\":\"locatie\"", gw.Sent[1]);
            Assert.Contains("\"valoare\":\"birou\"", gw.Sent[1]);
            Assert.Contains("pauze: devpilot", gw.Sent[1]);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    private sealed class SentGateway : IRehabGateway
    {
        public bool Configured => true;
        public bool HasSecret => true;
        public void SaveSecret(string secret) { }
        public List<string> Sent { get; } = [];
        public string Post(string entryJson) { Sent.Add(entryJson); return "ok"; }
        public string? Get(string query) => null;
    }
}
