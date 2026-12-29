namespace DevPilot.Models;

/// <summary>
/// The rehab profile of the break reminders: exercises come from a shared Google Sheet and finished breaks are written
/// back to it, so the phone app and the laptops show the same day. The address is not secret by itself; the secret is
/// kept encrypted for the Windows user (or in <c>DEVPILOT_REHAB_SECRET</c>), never in this file.
/// </summary>
public class RehabSettings
{
    public bool Enabled { get; set; }
    /// <summary>Address of the Apps Script web app (ends with /exec).</summary>
    public string ExecUrl { get; set; } = string.Empty;
    /// <summary>Minutes between two reads of the exercise list.</summary>
    public int SyncMinutes { get; set; } = 60;
    /// <summary>Written in the "device" column of the journal.</summary>
    public string DeviceName { get; set; } = "laptop";
    public DateTime? LastSync { get; set; }
    /// <summary>Morning and evening check-in (pain, feeling, medicines) on this computer, written to the same journal as the phone.</summary>
    public bool CheckinsEnabled { get; set; } = true;
    public string MorningTime { get; set; } = "09:00";
    public string EveningTime { get; set; } = "21:00";
    /// <summary>Minutes before an unanswered check-in comes back.</summary>
    public int CheckinRepeatMinutes { get; set; } = 15;
    /// <summary>How many sheet exercises one rehab break shows; each finished break moves on to the next ones of the pool.</summary>
    public int ExercisesPerBreak { get; set; } = 3;
    /// <summary>Minutes between two "change position" reminders of the rehab programme.</summary>
    public int PostureEveryMinutes { get; set; } = 20;
    /// <summary>Minutes between two exercise breaks of the rehab programme.</summary>
    public int ExerciseEveryMinutes { get; set; } = 40;
    /// <summary>Also rotate the sheet's exercises for bed and standing through the breaks (desk and chair ones come first); applied at the next sync.</summary>
    public bool IncludeHomeExercises { get; set; } = true;
    /// <summary>Ids (rehab-...) of every exercise of the sheet, package ones first; set by the sync, no texts.</summary>
    public List<string> DeskPool { get; set; } = [];
}
