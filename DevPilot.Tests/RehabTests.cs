using DevPilot.Core.Breaks;
using DevPilot.Core.Rehab;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class RehabTests
{
    private const string Sheet = """
        {"ok":true,"exercitii":[
          {"cod":"a1","nume_video":"Desk lift","descriere (note)":"Lift slowly.","context":"scaun, birou","activ":"da","validat_kineto":"da","animatie":"walk"},
          {"cod":"b2","nume_video":"(fara video) Floor move","descriere (note)":"On the floor.","context":"pat","activ":"da","validat_kineto":"nu","animatie":""},
          {"cod":"c3","nume_video":"Proposal","descriere (note)":"x","context":"pat","activ":"propunere","validat_kineto":"nu","animatie":""}
        ]}
        """;

    private sealed class FakeGateway : IRehabGateway
    {
        public bool Configured { get; set; } = true;
        public bool HasSecret => true;
        public void SaveSecret(string secret) { }
        public List<string> Sent { get; } = [];
        public Queue<string> Replies { get; } = new();
        public string Post(string entryJson)
        {
            var r = Replies.Count > 0 ? Replies.Dequeue() : "ok";
            if (r == "ok" || r == "duplicate") Sent.Add(entryJson);
            return r;
        }
        public string? Get(string query) => Sheet;
    }

    [Fact]
    public void Only_active_exercises_are_read_and_the_no_video_prefix_is_removed()
    {
        var items = RehabSheet.ParseExercises(Sheet);
        Assert.Equal(2, items.Count);
        Assert.Equal("Floor move", items[1].Name);
        Assert.True(items[0].Package);
        Assert.False(items[1].Package);
        Assert.Equal("Lift slowly.", items[0].Steps);
    }

    [Fact]
    public void Broken_json_gives_no_exercises()
    {
        Assert.Empty(RehabSheet.ParseExercises("not json"));
        Assert.Empty(RehabSheet.ParseExercises("{\"ok\":true}"));
    }

    [Fact]
    public void Apply_adds_updates_and_removes_exercises_and_builds_the_preset()
    {
        var s = new BreakSettings();
        s.Exercises.Add(new BreakExercise { Id = "rehab-gone", Name = "Old" });
        s.Exercises.Add(new BreakExercise { Id = "mine", Name = "Mine" });
        RehabSheet.Apply(s, RehabSheet.ParseExercises(Sheet));
        Assert.DoesNotContain(s.Exercises, e => e.Id == "rehab-gone");
        Assert.Contains(s.Exercises, e => e.Id == "mine");
        Assert.Contains(s.Exercises, e => e.Id == "rehab-a1" && e.Animation == "walk");
        var preset = Assert.Single(s.Presets, p => p.Id == RehabSheet.PresetId);
        Assert.Equal(["rehab-a1", "rehab-b2"], preset.Rules.First(r => r.Kind == BreakKind.Exercise).ExerciseIds);
        RehabSheet.Apply(s, RehabSheet.ParseExercises(Sheet));
        Assert.Single(s.Presets, p => p.Id == RehabSheet.PresetId);
        Assert.Single(s.Exercises, e => e.Id == "rehab-a1");
    }

    [Fact]
    public void A_finished_break_queues_one_entry_per_sheet_exercise_and_flush_sends_them_in_order()
    {
        var dir = Path.Combine(Path.GetTempPath(), "devpilot-rehab-" + Guid.NewGuid());
        try
        {
            var gw = new FakeGateway();
            var svc = new RehabService(gw, Path.Combine(dir, "out.jsonl"));
            var s = new BreakSettings { Rehab = new RehabSettings { Enabled = true } };
            var rule = new BreakRule { Name = "Rehab break", ExerciseIds = ["rehab-a1", "rehab-b2", "other"] };
            Assert.Equal(2, svc.LogOutcome(s, rule, BreakOutcome.Completed, new DateTime(2026, 12, 12, 10, 0, 0)));
            Assert.Equal(0, svc.LogOutcome(s, rule, BreakOutcome.Postponed, DateTime.Now));
            Assert.Equal(2, svc.Waiting);
            gw.Replies.Enqueue("ok");
            gw.Replies.Enqueue("offline");
            Assert.Equal(1, svc.Flush());
            Assert.Single(gw.Sent);
            Assert.Contains("\"valoare\":\"a1\"", gw.Sent[0]);
            Assert.DoesNotContain("secret", gw.Sent[0]);
            Assert.Equal(0, svc.Flush());
            Assert.Equal(2, gw.Sent.Count);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void Nothing_is_queued_when_the_profile_is_off_and_a_skip_is_logged_as_skip()
    {
        var dir = Path.Combine(Path.GetTempPath(), "devpilot-rehab-" + Guid.NewGuid());
        try
        {
            var svc = new RehabService(new FakeGateway(), Path.Combine(dir, "out.jsonl"));
            var rule = new BreakRule { Name = "R", ExerciseIds = ["rehab-a1"] };
            Assert.Equal(0, svc.LogOutcome(new BreakSettings(), rule, BreakOutcome.Completed, DateTime.Now));
            var on = new BreakSettings { Rehab = new RehabSettings { Enabled = true } };
            Assert.Equal(1, svc.LogOutcome(on, rule, BreakOutcome.Skipped, DateTime.Now));
            Assert.Equal(1, svc.Waiting);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
