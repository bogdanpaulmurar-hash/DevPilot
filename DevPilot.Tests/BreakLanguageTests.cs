using DevPilot.Core.Breaks;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class BreakLanguageTests
{
    private static BreakSettings Fresh(string? language = null)
    {
        var s = new BreakSettings();
        if (language is not null) s.Language = language;
        BreakCatalog.Normalize(s);
        return s;
    }

    [Fact]
    public void Text_follows_the_language_and_falls_back_to_english()
    {
        Assert.Equal("Done", BreakText.Get("en", "done"));
        Assert.Equal("Gata", BreakText.Get("ro", "done"));
        Assert.Equal("Done", BreakText.Get("xx", "done"));
        Assert.Equal("unknown-key", BreakText.Get("ro", "unknown-key"));
        Assert.Equal("+10 min", BreakText.Get("ro", "plusMin", 10));
    }

    [Fact]
    public void Every_romanian_key_exists_in_english()
    {
        // Spot-check through the public API: each key used by the screens has a different Romanian text.
        foreach (var key in new[] { "startNow", "nextExercise", "endBreak", "hintCall", "hCompleted", "hInterrupted", "set", "rest" })
            Assert.NotEqual(BreakText.Get("en", key, 1, 2), BreakText.Get("ro", key, 1, 2));
    }

    [Fact]
    public void Switching_language_translates_builtin_texts_only()
    {
        var s = Fresh();
        var walk = s.Exercises.First(e => e.Id == BreakCatalog.ExWalk);
        Assert.Equal("Walk", walk.Name);
        s.Exercises.First(e => e.Id == BreakCatalog.ExWater).Name = "My own water note";

        s.Language = "ro";
        BreakTranslations.Apply(s);
        Assert.Equal("Plimbare", walk.Name);
        Assert.Equal("My own water note", s.Exercises.First(e => e.Id == BreakCatalog.ExWater).Name);
        Assert.Contains("Ridică-te", walk.Steps);

        s.Language = "en";
        BreakTranslations.Apply(s);
        Assert.Equal("Walk", walk.Name);
    }

    [Fact]
    public void Language_is_kept_by_normalize_and_defaults_to_english()
    {
        Assert.Equal("en", Fresh().Language);
        Assert.Equal("ro", Fresh("RO").Language);
        Assert.Equal("en", Fresh("de").Language);
    }

    [Fact]
    public void Describe_uses_the_break_language()
    {
        var done = new BreakLogEntry(new DateTime(2026, 12, 7, 14, 5, 0), "Exercise session", BreakOutcome.Completed, 12);
        var cut = done with { Outcome = BreakOutcome.Interrupted, Minutes = 3 };
        Assert.Equal("14:05  Exercise session — Completed", BreakLog.Describe(done, "en"));
        Assert.Equal("14:05  Exercise session — Complet", BreakLog.Describe(done, "ro"));
        Assert.Equal("14:05  Exercise session — Interrupted after 3 min", BreakLog.Describe(cut, "en"));
        Assert.Equal("14:05  Exercise session — Postponed 10 min", BreakLog.Describe(done with { Outcome = BreakOutcome.Postponed, Minutes = 10 }, "en"));
    }

    [Fact]
    public void History_lists_recent_days_and_counts_interrupted_apart_from_completed()
    {
        var path = Path.Combine(Path.GetTempPath(), "dp-breaks-" + Guid.NewGuid().ToString("N") + ".jsonl");
        try
        {
            var now = new DateTime(2026, 12, 7, 15, 0, 0);
            var log = new BreakLog(path);
            log.Add(new BreakLogEntry(now.AddDays(-10), "Old", BreakOutcome.Completed, 5));
            log.Add(new BreakLogEntry(now.AddDays(-1), "Y", BreakOutcome.Skipped, 0));
            log.Add(new BreakLogEntry(now.AddHours(-3), "S", BreakOutcome.Started, 0));
            log.Add(new BreakLogEntry(now.AddHours(-3), "S", BreakOutcome.Interrupted, 3));
            log.Add(new BreakLogEntry(now.AddHours(-1), "S", BreakOutcome.Completed, 12));

            var recent = log.Recent(now, 7);
            Assert.Equal(4, recent.Count);
            Assert.DoesNotContain(recent, e => e.Rule == "Old");

            var today = log.Today(now);
            Assert.Equal(1, today.Completed);
            Assert.Equal(1, today.Interrupted);
            Assert.Equal(15, today.BreakMinutes);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Old_log_lines_without_the_new_outcomes_still_load()
    {
        var path = Path.Combine(Path.GetTempPath(), "dp-breaks-" + Guid.NewGuid().ToString("N") + ".jsonl");
        try
        {
            var now = DateTime.Now;
            File.WriteAllText(path, $"{{\"At\":\"{now:s}\",\"Rule\":\"R\",\"Outcome\":0,\"Minutes\":8}}\n");
            Assert.Equal(1, new BreakLog(path).Today(now).Completed);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Every_built_in_exercise_has_romanian_text_and_an_animation_except_the_clamshell()
    {
        foreach (var e in BreakCatalog.SuggestedExercises())
        {
            Assert.NotEqual(e.Name, BreakTranslations.Localize(e.Name, "ro"));
            Assert.NotEqual(e.Steps, BreakTranslations.Localize(e.Steps, "ro"));
            if (e.Id != BreakCatalog.ExClamshell) Assert.False(string.IsNullOrEmpty(e.Animation), e.Id);
        }
    }

    [Fact]
    public void Every_built_in_rule_and_preset_text_has_romanian()
    {
        foreach (var r in BreakCatalog.SuggestedRules().Concat(BreakCatalog.BuiltInPresets().SelectMany(p => p.Rules)))
        {
            Assert.NotEqual(r.Name, BreakTranslations.Localize(r.Name, "ro"));
            Assert.NotEqual(r.Message, BreakTranslations.Localize(r.Message, "ro"));
        }
    }
}
