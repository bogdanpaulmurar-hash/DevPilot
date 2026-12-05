namespace DevPilot.Models;

/// <summary>What a break reminder asks for. Only changes the wording and the default symbol.</summary>
public enum BreakKind { Posture, Break, Exercise, Micro }

/// <summary>How a reminder is shown when it is due.</summary>
public enum BreakDisplay
{
    /// <summary>Semi-dark overlay with a countdown on the chosen monitors.</summary>
    Overlay,
    /// <summary>Only a small card in the corner with a countdown; nothing is covered.</summary>
    Card,
}

/// <summary>One recurring reminder (for example "change position every 25 min for 1 min").</summary>
public class BreakRule
{
    public string Id { get; set; } = NewId.Short();
    public string Name { get; set; } = string.Empty;
    public BreakKind Kind { get; set; } = BreakKind.Break;
    public bool Enabled { get; set; } = true;
    /// <summary>Minutes of work between two reminders of this rule.</summary>
    public int EveryMinutes { get; set; } = 50;
    /// <summary>Length of the break in minutes.</summary>
    public int DurationMinutes { get; set; } = 8;
    public BreakDisplay Display { get; set; } = BreakDisplay.Overlay;
    /// <summary>Exercises shown during the break, in order (ids from the library). Empty = rest only.</summary>
    public List<string> ExerciseIds { get; set; } = [];
    /// <summary>Optional text on the overlay (for example "Stand up").</summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>An exercise of the library: suggested ones and the user's own.</summary>
public class BreakExercise
{
    public string Id { get; set; } = NewId.Short();
    public string Name { get; set; } = string.Empty;
    public int DurationSeconds { get; set; } = 60;
    /// <summary>Steps, one per line.</summary>
    public string Steps { get; set; } = string.Empty;
    /// <summary>True for the suggestions DevPilot ships (they can still be edited or removed).</summary>
    public bool Suggested { get; set; }
}

/// <summary>A named set of rules the user can switch to (for example "Return to office" or "Normal").</summary>
public class BreakPreset
{
    public string Id { get; set; } = NewId.Short();
    public string Name { get; set; } = string.Empty;
    public List<BreakRule> Rules { get; set; } = [];
}

/// <summary>Ergonomic breaks and posture reminders.</summary>
public class BreakSettings
{
    public const int MaxPostponeCap = 120;

    public bool Enabled { get; set; }
    /// <summary>Reminders run only inside these hours and days (the rest of the time nothing is counted).</summary>
    public string WorkFrom { get; set; } = "09:00";
    public string WorkTo { get; set; } = "17:30";
    /// <summary>Monday = 1 … Sunday = 7.</summary>
    public List<int> WorkDays { get; set; } = [1, 2, 3, 4, 5];

    public List<BreakRule> Rules { get; set; } = [];
    public List<BreakExercise> Exercises { get; set; } = [];
    /// <summary>The user's own presets (the suggested ones are built in).</summary>
    public List<BreakPreset> Presets { get; set; } = [];
    /// <summary>Set once the suggested rules and exercises were added, so deleting them sticks.</summary>
    public int SeedVersion { get; set; }

    /// <summary>Minutes before a reminder when the notice pops up. 0 = no notice, the break starts directly.</summary>
    public int NoticeMinutes { get; set; } = 2;
    /// <summary>Postpone choices offered on the notice, in minutes.</summary>
    public List<int> PostponeOptions { get; set; } = [5, 10, 15];
    /// <summary>Total postponing allowed for one reminder; after that only "Start" is offered (not during a call).</summary>
    public int PostponeCapMinutes { get; set; } = 30;

    /// <summary>Overlay darkness, 0.5 – 0.95.</summary>
    public double OverlayOpacity { get; set; } = 0.82;
    /// <summary>Monitors (device names such as \\.\DISPLAY2) that never get the overlay.</summary>
    public List<string> ExcludedMonitors { get; set; } = [];
    /// <summary>Leave free every monitor where one of <see cref="CallApps"/> has a window.</summary>
    public bool SkipMonitorsWithCallApps { get; set; } = true;
    /// <summary>Process names of call / meeting apps (without .exe).</summary>
    public List<string> CallApps { get; set; } = ["ms-teams", "Teams", "Zoom", "Webex", "CiscoCollabHost", "slack"];

    /// <summary>No forced break while the microphone or camera is in use (a call).</summary>
    public bool DetectCalls { get; set; } = true;
    /// <summary>Apps whose microphone use is not a call (dictation, recorders). Matched in the app id or path.</summary>
    public List<string> IgnoredMicApps { get; set; } = [];
    /// <summary>Minutes to wait after a call ends before a deferred break is offered again.</summary>
    public int AfterCallMinutes { get; set; } = 2;

    /// <summary>Seconds to hold "Skip" on the overlay to end a break early.</summary>
    public int SkipHoldSeconds { get; set; } = 3;
    /// <summary>Skips per day with the hold only; beyond that the word "skip" has to be typed as well.</summary>
    public int SkipsPerDay { get; set; } = 3;
    /// <summary>After a skipped break the reminder comes back after this many minutes.</summary>
    public int SkipRetryMinutes { get; set; } = 20;

    /// <summary>Time away from the keyboard counts as a break when it is at least as long as the break.</summary>
    public bool IdleCountsAsBreak { get; set; } = true;
    public bool PlaySound { get; set; }

    /// <summary>Reminders paused until this time (manual pause from the tray or the page).</summary>
    public DateTime? PausedUntil { get; set; }
}
