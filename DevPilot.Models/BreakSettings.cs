namespace DevPilot.Models;

/// <summary>What a break reminder asks for. Only changes the wording and the default symbol.</summary>
public enum BreakKind { Posture, Break, Exercise, Micro }

/// <summary>Screen corner where the small break and check-in cards appear.</summary>
public enum NoticeCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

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
    /// <summary>The break lasts as long as its exercises (sets, rests) take; <see cref="DurationMinutes"/> is then ignored.</summary>
    public bool AutoDuration { get; set; }
    /// <summary>Close the apps listed in <see cref="BreakSettings.PauseApps"/> while this break runs, and open them again afterwards.</summary>
    public bool CloseApps { get; set; }
}

/// <summary>An exercise of the library: suggested ones and the user's own.</summary>
public class BreakExercise
{
    public string Id { get; set; } = NewId.Short();
    public string Name { get; set; } = string.Empty;
    public int DurationSeconds { get; set; } = 60;
    /// <summary>Steps, one per line.</summary>
    public string Steps { get; set; } = string.Empty;
    /// <summary>How many times it is done in a row.</summary>
    public int Sets { get; set; } = 1;
    /// <summary>Rest between two sets.</summary>
    public int RestSeconds { get; set; } = 30;
    /// <summary>Id of the animation shown with it (see <c>FigureAnimations</c>); empty = none.</summary>
    public string Animation { get; set; } = string.Empty;
    /// <summary>True for the suggestions DevPilot ships (they can still be edited or removed).</summary>
    public bool Suggested { get; set; }
    /// <summary>Switched off = never used in any reminder (without losing the exercise or its place in the reminders).</summary>
    public bool Enabled { get; set; } = true;
    /// <summary>Direction of the spine movement: "" (none or not spinal), "neutral", "extension" or "flexion". Only a label; directional ones ship switched off.</summary>
    public string Direction { get; set; } = string.Empty;
}

/// <summary>A named set of rules the user can switch to (for example "Return to office" or "Normal").</summary>
public class BreakPreset
{
    public string Id { get; set; } = NewId.Short();
    public string Name { get; set; } = string.Empty;
    public List<BreakRule> Rules { get; set; } = [];
}

/// <summary>A daily window with no reminders (lunch, a fixed meeting block). The timers start again when it ends.</summary>
public class QuietPeriod
{
    public string Id { get; set; } = NewId.Short();
    public string Name { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public string From { get; set; } = "12:30";
    public string To { get; set; } = "13:30";
    /// <summary>Monday = 1 … Sunday = 7.</summary>
    public List<int> Days { get; set; } = [1, 2, 3, 4, 5];
}

/// <summary>An app closed while a break runs and opened again after it.</summary>
public class PauseApp
{
    public string Id { get; set; } = NewId.Short();
    /// <summary>Process name without .exe.</summary>
    public string ProcessName { get; set; } = string.Empty;
    /// <summary>What opens it again: a protocol (ms-teams:) or a path. Empty = the path it was started from.</summary>
    public string Restart { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
}

/// <summary>Reading meetings from the local Outlook calendar (classic Outlook, start and end times only).</summary>
public class CalendarSettings
{
    public bool Enabled { get; set; }
    /// <summary>A break must end this many minutes before a meeting starts.</summary>
    public int BufferBeforeMinutes { get; set; } = 5;
    public bool IncludeTentative { get; set; } = true;
    public bool IncludeAllDay { get; set; }
    public bool IncludeDeclined { get; set; }
    /// <summary>Count free / "working elsewhere" items too (normally they are not meetings).</summary>
    public bool IncludeFree { get; set; }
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

    /// <summary>A shorter reminder due within this many minutes of a longer one becomes part of the longer one.</summary>
    public int MergeMinutes { get; set; } = 10;
    /// <summary>Longest time of one set of an exercise.</summary>
    public int MaxSetMinutes { get; set; } = 5;
    public List<QuietPeriod> QuietPeriods { get; set; } = [];
    public List<PauseApp> PauseApps { get; set; } = [];
    public CalendarSettings Calendar { get; set; } = new();
    /// <summary>Shared rehab sheet (exercises in, finished breaks out).</summary>
    public RehabSettings Rehab { get; set; } = new();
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
    /// <summary>Nothing is shown (no notice, no countdown) while a call, a presentation or a meeting is going on; the reminder waits silently.</summary>
    public bool QuietWhileBlocked { get; set; } = true;
    /// <summary>Full-screen apps, presentation mode and screen sharing count as a call too.</summary>
    public bool DetectPresenting { get; set; } = true;
    /// <summary>A call stays "on" this long after the last sign of it (a muted or paused microphone must not end it).</summary>
    public int CallGraceSeconds { get; set; } = 45;

    /// <summary>Seconds to hold "Skip" on the overlay to end a break early.</summary>
    public int SkipHoldSeconds { get; set; } = 3;
    /// <summary>Skips per day with the hold only; beyond that the word "skip" has to be typed as well.</summary>
    public int SkipsPerDay { get; set; } = 3;
    /// <summary>After a skipped break the reminder comes back after this many minutes.</summary>
    public int SkipRetryMinutes { get; set; } = 20;

    /// <summary>Time away from the keyboard counts as a break when it is at least as long as the break.</summary>
    public bool IdleCountsAsBreak { get; set; } = true;
    public bool PlaySound { get; set; }
    /// <summary>Corner of the work area for the notice, countdown card and rehab check-in card.</summary>
    public NoticeCorner NoticeCorner { get; set; } = NoticeCorner.TopLeft;

    /// <summary>Reminders paused until this time (manual pause from the tray or the page).</summary>
    public DateTime? PausedUntil { get; set; }
    /// <summary>Language of everything the break screens say ("en" or "ro"); independent of the rest of the app.</summary>
    public string Language { get; set; } = "en";
}
