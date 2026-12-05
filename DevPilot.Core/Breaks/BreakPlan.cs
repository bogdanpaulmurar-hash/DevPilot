using DevPilot.Models;

namespace DevPilot.Core.Breaks;

/// <summary>One exercise placed in the break's timeline.</summary>
public sealed record BreakStep(BreakExercise? Exercise, TimeSpan Start, TimeSpan Length)
{
    public TimeSpan End => Start + Length;
    public string Title => Exercise?.Name ?? "Rest";
    public IReadOnlyList<string> Steps => Exercise is null
        ? ["Stay away from the screen. Walk, stand, or rest lying down."]
        : Exercise.Steps.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
}

/// <summary>Spreads the chosen exercises over the break: in order, each for its own duration, rest in the time left.</summary>
public static class BreakPlan
{
    public static IReadOnlyList<BreakStep> Build(BreakRule rule, IReadOnlyList<BreakExercise> library)
    {
        var total = BreakScheduler.Duration(rule);
        var steps = new List<BreakStep>();
        var at = TimeSpan.Zero;
        foreach (var id in rule.ExerciseIds)
        {
            if (library.FirstOrDefault(e => e.Id == id) is not { } ex) continue;
            if (at >= total) break;
            var len = TimeSpan.FromSeconds(Math.Max(10, ex.DurationSeconds));
            if (at + len > total) len = total - at;
            steps.Add(new BreakStep(ex, at, len));
            at += len;
        }
        // The last exercise fills the rest when it is the only one; otherwise the rest is plain rest.
        if (at < total)
        {
            if (steps.Count == 1) steps[0] = steps[0] with { Length = total };
            else steps.Add(new BreakStep(null, at, total - at));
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
