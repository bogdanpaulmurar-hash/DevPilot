using DevPilot.Models;

namespace DevPilot.Core.Breaks;

/// <summary>One part of the break's timeline: a set of an exercise, or a rest.</summary>
public sealed record BreakStep(BreakExercise? Exercise, TimeSpan Start, TimeSpan Length, int Set = 1, int Sets = 1, bool IsRest = false, string Language = "en")
{
    public TimeSpan End => Start + Length;
    public string Title => IsRest || Exercise is null ? BreakText.Get(Language, "rest") : Exercise.Name;
    /// <summary>"Set 1 of 2", or empty for a single set and for a rest.</summary>
    public string SetLabel => !IsRest && Exercise is not null && Sets > 1 ? BreakText.Get(Language, "set", Set, Sets) : string.Empty;
    /// <summary>Animation id (empty = none). A rest keeps the animation of the exercise it follows, paused by the view.</summary>
    public string Animation => Exercise?.Animation ?? string.Empty;

    public IReadOnlyList<string> Steps => IsRest || Exercise is null
        ? [Exercise is not null && Set < Sets ? BreakText.Get(Language, "restNext", Set + 1, Sets) : BreakText.Get(Language, "restFree")]
        : Exercise.Steps.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
}

/// <summary>Spreads the chosen exercises over the break: each one in its sets, with rests between the sets.</summary>
public static class BreakPlan
{
    /// <summary>Time the exercises of a rule take: the sets of every exercise plus the rests between the sets.</summary>
    public static TimeSpan Raw(BreakRule rule, IReadOnlyList<BreakExercise> library)
    {
        var total = TimeSpan.Zero;
        foreach (var id in rule.ExerciseIds)
        {
            if (library.FirstOrDefault(e => e.Id == id && e.Enabled) is not { } ex) continue;
            int sets = Math.Clamp(ex.Sets, 1, 10);
            total += TimeSpan.FromSeconds(Math.Max(10, ex.DurationSeconds) * sets + Math.Clamp(ex.RestSeconds, 0, 300) * (sets - 1));
        }
        return total;
    }

    /// <summary>How long the break lasts: the exercises (when the rule says so and has some), else the minutes of the rule.</summary>
    public static TimeSpan DurationOf(BreakRule rule, IReadOnlyList<BreakExercise> library)
    {
        if (rule.AutoDuration && Raw(rule, library) is { } raw && raw > TimeSpan.Zero)
            return TimeSpan.FromSeconds(Math.Clamp(Math.Ceiling(raw.TotalSeconds), 60, 3600));
        return BreakScheduler.Duration(rule);
    }

    public static IReadOnlyList<BreakStep> Build(BreakRule rule, IReadOnlyList<BreakExercise> library, string language = "en")
    {
        var total = DurationOf(rule, library);
        var steps = new List<BreakStep>();
        var at = TimeSpan.Zero;
        foreach (var id in rule.ExerciseIds)
        {
            if (library.FirstOrDefault(e => e.Id == id && e.Enabled) is not { } ex) continue;
            int sets = Math.Clamp(ex.Sets, 1, 10);
            var len = TimeSpan.FromSeconds(Math.Max(10, ex.DurationSeconds));
            var rest = TimeSpan.FromSeconds(Math.Clamp(ex.RestSeconds, 0, 300));
            for (int set = 1; set <= sets; set++)
            {
                if (at >= total) break;
                var l = at + len > total ? total - at : len;
                steps.Add(new BreakStep(ex, at, l, set, sets, Language: language));
                at += l;
                if (set < sets && rest > TimeSpan.Zero && at < total)
                {
                    var r = at + rest > total ? total - at : rest;
                    steps.Add(new BreakStep(ex, at, r, set, sets, IsRest: true, Language: language));
                    at += r;
                }
            }
        }
        // Time left: the only single-set exercise fills it, otherwise it is plain rest.
        if (at < total)
        {
            if (steps.Count == 1 && steps[0].Sets == 1) steps[0] = steps[0] with { Length = total };
            else steps.Add(new BreakStep(null, at, total - at, Language: language));
        }
        return steps;
    }

    /// <summary>Index of the step at <paramref name="elapsed"/> (the last one once time is up).</summary>
    public static int StepAt(IReadOnlyList<BreakStep> steps, TimeSpan elapsed)
    {
        for (int i = 0; i < steps.Count; i++)
            if (elapsed < steps[i].End) return i;
        return Math.Max(0, steps.Count - 1);
    }

    /// <summary>"7:05" / "0:42" / "1:02:00".</summary>
    public static string Clock(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        int secs = (int)Math.Ceiling(t.TotalSeconds);
        return secs >= 3600 ? $"{secs / 3600}:{secs / 60 % 60:00}:{secs % 60:00}" : $"{secs / 60}:{secs % 60:00}";
    }
}
