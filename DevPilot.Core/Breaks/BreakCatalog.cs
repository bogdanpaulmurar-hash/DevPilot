using DevPilot.Models;

namespace DevPilot.Core.Breaks;

/// <summary>
/// Suggested exercises, rules and presets, plus the repair of loaded break settings.
/// The suggestions are general, low-risk movements; the page says to confirm them with a physiotherapist.
/// </summary>
public static class BreakCatalog
{
    public const int CurrentSeed = 1;

    public const string ExWalk = "sx-walk";
    public const string ExStand = "sx-stand";
    public const string ExLegsUp = "sx-legs-up";
    public const string ExBreathing = "sx-breath";
    public const string ExShoulders = "sx-shoulders";
    public const string ExCalves = "sx-calves";
    public const string ExWater = "sx-water";
    public const string ExEyes = "sx-eyes";

    public const string RulePosture = "sr-posture";
    public const string RuleBreak = "sr-break";

    public const string PresetGentle = "builtin-gentle";
    public const string PresetNormal = "builtin-normal";
    public const string PresetLight = "builtin-light";

    /// <summary>Shown on the page and on the overlay.</summary>
    public const string Disclaimer =
        "General suggestions, not medical advice. Check them with your physiotherapist or doctor, and stop any movement that causes pain.";

    public static List<BreakExercise> SuggestedExercises() =>
    [
        Ex(ExWalk, "Walk", 180, "Stand up slowly, using the desk if needed.\nWalk at an easy pace (corridor, to the window, get water).\nKeep your back upright, look ahead, relax the shoulders."),
        Ex(ExStand, "Stand and reset posture", 60, "Stand with feet hip-width apart, weight on both feet.\nLet the shoulders drop back and down; chin slightly in.\nBreathe calmly and shift your weight gently from one foot to the other."),
        Ex(ExLegsUp, "Lie on your back, legs raised", 300, "Lie on your back on a mat or bed.\nRest the lower legs on a chair or cushions, knees and hips bent about 90°.\nArms by your side, breathe slowly. Get up by rolling onto your side first."),
        Ex(ExBreathing, "Calm breathing", 60, "Sit or stand upright.\nBreathe in through the nose for 4 seconds, letting the belly expand.\nBreathe out slowly for 6 seconds. Repeat."),
        Ex(ExShoulders, "Shoulder rolls and neck release", 60, "Roll both shoulders slowly backwards 10 times.\nTurn the head gently left and right, without forcing.\nKeep the lower back still."),
        Ex(ExCalves, "Calf raises at the desk", 60, "Stand and hold the desk lightly.\nRise slowly onto your toes, then lower. 10–15 times.\nKeep the back straight; do not lean forward."),
        Ex(ExWater, "Drink water", 30, "Drink a glass of water.\nRefill the bottle for the next hour."),
        Ex(ExEyes, "Rest your eyes", 30, "Look at something at least 6 m away for 20–30 seconds.\nBlink slowly a few times."),
    ];

    public static List<BreakRule> SuggestedRules() =>
    [
        new BreakRule
        {
            Id = RulePosture, Name = "Change position", Kind = BreakKind.Posture, EveryMinutes = 25, DurationMinutes = 1,
            Display = BreakDisplay.Overlay, Message = "Stand up or change position.", ExerciseIds = [ExStand],
        },
        new BreakRule
        {
            Id = RuleBreak, Name = "Movement break", Kind = BreakKind.Break, EveryMinutes = 50, DurationMinutes = 8,
            Display = BreakDisplay.Overlay, Message = "Step away from the screen.",
            ExerciseIds = [ExWalk, ExLegsUp],
        },
    ];

    /// <summary>Built-in presets; their rules are copies, so applying one never shares objects with it.</summary>
    public static List<BreakPreset> BuiltInPresets() =>
    [
        new BreakPreset
        {
            Id = PresetGentle, Name = "Return to work (frequent)",
            Rules =
            [
                Rule("Change position", BreakKind.Posture, 20, 1, "Stand up or change position.", ExStand),
                Rule("Movement break", BreakKind.Break, 45, 10, "Step away from the screen.", ExWalk, ExLegsUp),
                Rule("Water", BreakKind.Micro, 60, 1, "Drink some water.", BreakDisplay.Card, ExWater),
            ],
        },
        new BreakPreset { Id = PresetNormal, Name = "Normal", Rules = SuggestedRules() },
        new BreakPreset
        {
            Id = PresetLight, Name = "Light (busy day)",
            Rules =
            [
                Rule("Change position", BreakKind.Posture, 30, 1, "Stand up or change position.", BreakDisplay.Card, ExStand),
                Rule("Movement break", BreakKind.Break, 60, 5, "Step away from the screen.", ExWalk),
            ],
        },
    ];

    /// <summary>Copies the rules of a preset into the settings (new ids, so the preset stays untouched).</summary>
    public static void ApplyPreset(BreakSettings s, BreakPreset preset)
    {
        s.Rules = preset.Rules.Select(Copy).ToList();
    }

    /// <summary>Saves the current rules as a user preset (replacing one with the same name).</summary>
    public static BreakPreset SaveAsPreset(BreakSettings s, string name)
    {
        name = string.IsNullOrWhiteSpace(name) ? "My preset" : name.Trim();
        s.Presets.RemoveAll(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        var preset = new BreakPreset { Name = name, Rules = s.Rules.Select(Copy).ToList() };
        s.Presets.Add(preset);
        return preset;
    }

    public static BreakRule Copy(BreakRule r) => new()
    {
        Name = r.Name, Kind = r.Kind, Enabled = r.Enabled, EveryMinutes = r.EveryMinutes, DurationMinutes = r.DurationMinutes,
        Display = r.Display, ExerciseIds = [.. r.ExerciseIds], Message = r.Message,
    };

    /// <summary>Repairs loaded settings and adds the suggestions once.</summary>
    public static void Normalize(BreakSettings s)
    {
        s.Rules ??= [];
        s.Exercises ??= [];
        s.Presets ??= [];
        s.WorkDays ??= [];
        s.PostponeOptions ??= [];
        s.ExcludedMonitors ??= [];
        s.CallApps ??= [];
        s.IgnoredMicApps ??= [];
        s.WorkFrom = string.IsNullOrWhiteSpace(s.WorkFrom) ? "09:00" : s.WorkFrom.Trim();
        s.WorkTo = string.IsNullOrWhiteSpace(s.WorkTo) ? "17:30" : s.WorkTo.Trim();

        if (s.SeedVersion < CurrentSeed)
        {
            var have = s.Exercises.Select(e => e.Id).ToHashSet();
            s.Exercises.AddRange(SuggestedExercises().Where(e => !have.Contains(e.Id)));
            if (s.Rules.Count == 0) s.Rules.AddRange(SuggestedRules());
            s.SeedVersion = CurrentSeed;
        }

        var seen = new HashSet<string>();
        foreach (var e in s.Exercises)
        {
            if (string.IsNullOrWhiteSpace(e.Id) || !seen.Add(e.Id)) { e.Id = NewId.Short(); seen.Add(e.Id); }
            e.Name ??= string.Empty;
            e.Steps ??= string.Empty;
            e.DurationSeconds = Math.Clamp(e.DurationSeconds, 10, 3600);
        }
        var exerciseIds = seen.ToHashSet();
        seen.Clear();
        foreach (var r in s.Rules) NormalizeRule(r, seen, exerciseIds);
        foreach (var p in s.Presets)
        {
            if (string.IsNullOrWhiteSpace(p.Id)) p.Id = NewId.Short();
            p.Name ??= string.Empty;
            p.Rules ??= [];
            var pseen = new HashSet<string>();
            foreach (var r in p.Rules) NormalizeRule(r, pseen, exerciseIds);
        }

        s.WorkDays = s.WorkDays.Where(d => d is >= 1 and <= 7).Distinct().Order().ToList();
        s.PostponeOptions = s.PostponeOptions.Where(m => m is >= 1 and <= 120).Distinct().Order().Take(4).ToList();
        if (s.PostponeOptions.Count == 0) s.PostponeOptions = [5, 10, 15];
        s.NoticeMinutes = Math.Clamp(s.NoticeMinutes, 0, 30);
        s.PostponeCapMinutes = Math.Clamp(s.PostponeCapMinutes, 0, BreakSettings.MaxPostponeCap);
        s.OverlayOpacity = Math.Clamp(double.IsFinite(s.OverlayOpacity) ? s.OverlayOpacity : 0.82, 0.5, 0.95);
        s.AfterCallMinutes = Math.Clamp(s.AfterCallMinutes, 0, 30);
        s.SkipHoldSeconds = Math.Clamp(s.SkipHoldSeconds, 1, 30);
        s.SkipsPerDay = Math.Clamp(s.SkipsPerDay, 0, 20);
        s.SkipRetryMinutes = Math.Clamp(s.SkipRetryMinutes, 1, 240);
        s.CallApps = CleanNames(s.CallApps);
        s.IgnoredMicApps = CleanNames(s.IgnoredMicApps);
        s.ExcludedMonitors = s.ExcludedMonitors.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void NormalizeRule(BreakRule r, HashSet<string> seen, HashSet<string> exerciseIds)
    {
        if (string.IsNullOrWhiteSpace(r.Id) || !seen.Add(r.Id)) { r.Id = NewId.Short(); seen.Add(r.Id); }
        r.Name ??= string.Empty;
        r.Message ??= string.Empty;
        r.ExerciseIds = (r.ExerciseIds ?? []).Where(exerciseIds.Contains).ToList();
        r.EveryMinutes = Math.Clamp(r.EveryMinutes, 5, 480);
        r.DurationMinutes = Math.Clamp(r.DurationMinutes, 1, 60);
        if (!Enum.IsDefined(r.Kind)) r.Kind = BreakKind.Break;
        if (!Enum.IsDefined(r.Display)) r.Display = BreakDisplay.Overlay;
    }

    /// <summary>"ms-teams.exe" → "ms-teams"; trims, drops empties and duplicates.</summary>
    public static List<string> CleanNames(IEnumerable<string> names) => names
        .Select(n => n?.Trim() ?? string.Empty)
        .Select(n => n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n[..^4] : n)
        .Where(n => n.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    public static string KindLabel(BreakKind kind) => kind switch
    {
        BreakKind.Posture => "Change of position",
        BreakKind.Exercise => "Exercises",
        BreakKind.Micro => "Short reminder",
        _ => "Break",
    };

    private static BreakExercise Ex(string id, string name, int seconds, string steps) =>
        new() { Id = id, Name = name, DurationSeconds = seconds, Steps = steps, Suggested = true };

    private static BreakRule Rule(string name, BreakKind kind, int every, int duration, string message, params string[] exercises) =>
        Rule(name, kind, every, duration, message, BreakDisplay.Overlay, exercises);

    private static BreakRule Rule(string name, BreakKind kind, int every, int duration, string message, BreakDisplay display, params string[] exercises) =>
        new() { Name = name, Kind = kind, EveryMinutes = every, DurationMinutes = duration, Message = message, Display = display, ExerciseIds = [.. exercises] };
}
