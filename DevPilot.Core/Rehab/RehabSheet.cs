using System.Text.Json;
using DevPilot.Core.Breaks;
using DevPilot.Models;

namespace DevPilot.Core.Rehab;

/// <summary>The gateway to the shared sheet (an Apps Script web app). Entries are sent without the secret; the gateway adds it.</summary>
public interface IRehabGateway
{
    /// <summary>Address and secret are both set.</summary>
    bool Configured { get; }
    bool HasSecret { get; }
    void SaveSecret(string secret);
    /// <summary>"ok", "duplicate", "offline" or "error: …".</summary>
    string Post(string entryJson);
    /// <summary>The raw JSON of a read (for example <c>what=exercitii</c>), or null when offline or refused.</summary>
    string? Get(string query);
}

/// <summary>One exercise row of the sheet.</summary>
public sealed record RehabExercise(string Code, string Name, string Steps, string Context, bool Package, string Animation);

/// <summary>Reading the exercise list and writing journal entries. The texts stay in the sheet; nothing here is health data.</summary>
public static class RehabSheet
{
    public const string IdPrefix = "rehab-";
    public const string PresetId = "rehab-preset";

    private static string Prop(JsonElement row, string startsWith)
    {
        foreach (var p in row.EnumerateObject())
            if (p.Name.StartsWith(startsWith, StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String)
                return p.Value.GetString() ?? string.Empty;
        return string.Empty;
    }

    /// <summary>Active exercises of the "exercitii" tab.</summary>
    public static IReadOnlyList<RehabExercise> ParseExercises(string json)
    {
        var list = new List<RehabExercise>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("exercitii", out var rows) || rows.ValueKind != JsonValueKind.Array) return list;
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object) continue;
                if (!string.Equals(Prop(row, "activ"), "da", StringComparison.OrdinalIgnoreCase)) continue;
                var code = Prop(row, "cod").Trim();
                if (code.Length == 0) continue;
                var name = Prop(row, "nume_video").Trim();
                const string noVideo = "(fara video) ";
                if (name.StartsWith(noVideo, StringComparison.OrdinalIgnoreCase)) name = name[noVideo.Length..];
                list.Add(new RehabExercise(code, name.Trim(), Prop(row, "descriere").Trim(), Prop(row, "context"),
                    Prop(row, "validat_kineto").StartsWith("da", StringComparison.OrdinalIgnoreCase), Prop(row, "animatie").Trim()));
            }
        }
        catch (JsonException) { }
        return list;
    }

    /// <summary>
    /// Puts the sheet's exercises into the library (ids start with "rehab-"; ones that left the sheet are removed) and
    /// refreshes the "Rehab" preset: a posture reminder and a break with the desk exercises of the kinetotherapist's package.
    /// The intervals are not medically validated; they can be edited like any preset.
    /// </summary>
    public static void Apply(BreakSettings s, IReadOnlyList<RehabExercise> items)
    {
        var ids = items.Select(i => IdPrefix + i.Code).ToHashSet();
        s.Exercises.RemoveAll(e => e.Id.StartsWith(IdPrefix, StringComparison.Ordinal) && !ids.Contains(e.Id));
        foreach (var i in items)
        {
            var id = IdPrefix + i.Code;
            var ex = s.Exercises.FirstOrDefault(e => e.Id == id);
            if (ex is null)
            {
                ex = new BreakExercise { Id = id, DurationSeconds = 60, Sets = 2, RestSeconds = 30 };
                s.Exercises.Add(ex);
            }
            ex.Name = i.Name;
            ex.Steps = i.Steps;
            if (FigureAnimations.All.Any(a => a.Id == i.Animation)) ex.Animation = i.Animation;
        }

        // every desk exercise of the sheet (the kinetotherapist's package first, then the ones added in the phone app);
        // one break shows a few of them and each finished break moves on, see RehabRotation
        // (optionally also the bed and standing ones, after the desk ones: a break can be skipped when it does not fit the place)
        s.Rehab.DeskPool = items.Where(i => s.Rehab.IncludeHomeExercises || IsDesk(i))
            .OrderByDescending(i => i.Package).ThenByDescending(IsDesk)
            .Select(i => IdPrefix + i.Code).ToList();
        RebuildPreset(s);
    }

    /// <summary>The desk pool without the exercises the user switched off.</summary>
    public static List<string> ActivePool(BreakSettings s) =>
        s.Rehab.DeskPool.Where(id => s.Exercises.Any(e => e.Id == id && e.Enabled)).ToList();

    /// <summary>(Re)creates the "Rehab (from the sheet)" preset from the active pool and the intervals of the rehab settings.</summary>
    public static BreakPreset RebuildPreset(BreakSettings s)
    {
        var desk = ActivePool(s).Take(Math.Clamp(s.Rehab.ExercisesPerBreak, 1, 6)).ToList();
        var preset = new BreakPreset
        {
            Id = PresetId,
            Name = "Rehab (from the sheet)",
            Rules =
            [
                new BreakRule { Id = IdPrefix + "pos", Name = "Change position", Kind = BreakKind.Posture, EveryMinutes = Math.Clamp(s.Rehab.PostureEveryMinutes, 5, 240), DurationMinutes = 1, Display = BreakDisplay.Card },
                new BreakRule { Id = IdPrefix + "break", Name = "Rehab break", Kind = BreakKind.Exercise, EveryMinutes = Math.Clamp(s.Rehab.ExerciseEveryMinutes, 5, 240), DurationMinutes = 5, AutoDuration = desk.Count > 0, ExerciseIds = desk },
            ],
        };
        s.Presets.RemoveAll(p => p.Id == PresetId);
        s.Presets.Add(preset);
        return preset;
    }

    /// <summary>
    /// The general (shipped) exercises that show the same animation as an exercise of the sheet and are still switched on:
    /// most likely the same movement twice in the library. Only a hint; nothing is changed by itself.
    /// </summary>
    public static IReadOnlyList<BreakExercise> GeneralDuplicates(BreakSettings s)
    {
        var sheet = s.Exercises.Where(e => e.Id.StartsWith(IdPrefix, StringComparison.Ordinal) && e.Animation.Length > 0)
            .Select(e => e.Animation).ToHashSet(StringComparer.Ordinal);
        return s.Exercises.Where(e => !e.Id.StartsWith(IdPrefix, StringComparison.Ordinal) && e.Enabled && e.Animation.Length > 0 && sheet.Contains(e.Animation)).ToList();
    }

    private static bool IsDesk(RehabExercise i) =>
        i.Context.Contains("birou", StringComparison.OrdinalIgnoreCase) || i.Context.Contains("scaun", StringComparison.OrdinalIgnoreCase);

    /// <summary>One journal row as the gateway expects it (without the secret). The id is made once, so a retry never duplicates it.</summary>
    public static string EntryJson(string tip, string value, string comment, string device, DateTime at, string slot = "") =>
        JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["id"] = Guid.NewGuid().ToString(),
            ["data"] = at.ToString("yyyy-MM-dd"),
            ["ora"] = at.ToString("HH:mm"),
            ["device"] = device,
            ["tip"] = tip,
            ["slot"] = slot,
            ["valoare"] = value,
            ["comentariu"] = comment,
        });

    /// <summary>The journal row for the morning choice of work place and break source.</summary>
    public static string DayModeEntry(DayMode m, string device, DateTime at) =>
        EntryJson("locatie", m.Place, "pauze: " + m.Notify, device, at);

    /// <summary>Slots (date|type) already answered on any device, from <c>what=slots</c>.</summary>
    public static IReadOnlyList<string> ParseAnswered(string json)
    {
        var list = new List<string>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("answered", out var a) && a.ValueKind == JsonValueKind.Array)
                foreach (var v in a.EnumerateArray())
                    if (v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString())) list.Add(v.GetString()!);
        }
        catch (JsonException) { }
        return list;
    }

    /// <summary>The comment column of a check-in, in the format the phone app writes (so the daily summary reads both alike).</summary>
    public static string CheckinComment(CheckinAnswer a, bool evening)
    {
        var parts = new List<string>
        {
            "simt: " + (string.IsNullOrWhiteSpace(a.Feeling) ? "-" : a.Feeling),
            "meds: " + (a.Medicines is { } names ? (names.Count == 0 ? "-" : string.Join(", ", names)) : a.MedsTaken is null ? "-" : a.MedsTaken.Value ? "da" : "nu"),
        };
        if (a.PainZones is { Count: > 0 } zones) parts.Add(RehabBody.PainSummary(zones));
        if (a.Numbness is not null || a.NumbnessSide is not null || a.NumbnessZones is { Count: > 0 }) parts.Add("amorteala: " + RehabBody.NumbnessSummary(a.NumbnessSide, a.Numbness, a.NumbnessZones));
        if (evening) parts.Add("pasi: " + (string.IsNullOrWhiteSpace(a.Steps) ? "-" : new string(a.Steps.Where(char.IsDigit).ToArray())));
        if (!string.IsNullOrWhiteSpace(a.Note)) parts.Add("nota: " + a.Note.Trim().Replace(';', ','));
        return string.Join("; ", parts);
    }
}

/// <summary>What was answered in a check-in. Feeling is written as "Bine", "Așa și așa" or "Rău" whatever the screen language.</summary>
/// <remarks>
/// The last four are the detailed answers the phone app also gives: the medicines taken by name (when the list is known;
/// otherwise <c>MedsTaken</c> is a plain yes/no), the pain zones (ids from <see cref="RehabBody.PainZones"/>), and numbness
/// as a level 1-10 and a side ("stânga" / "dreapta").
/// </remarks>
public sealed record CheckinAnswer(int Pain, string Feeling, bool? MedsTaken, string Steps, string Note, string? Place = null, string? Notify = null,
    IReadOnlyList<string>? Medicines = null, IReadOnlyList<int>? PainZones = null, int? Numbness = null, string? NumbnessSide = null,
    string? SitDuration = null, string? SitOnset = null, IReadOnlyList<int>? NumbnessZones = null, string? SitPosition = null);

/// <summary>
/// Where today is worked ("birou", "munca_acasa" for the home desk, or "acasa"/"liber" without work) and where the break reminders go ("telefon", "devpilot" or "fara"), as chosen in the
/// morning check-in on any device. Without a choice nothing changes: this computer behaves as before.
/// </summary>
public sealed record DayMode(string Place, string Notify)
{
    public bool LaptopBreaks => Place is "birou" or "munca_acasa" && Notify == "devpilot";

    /// <summary>A day of work with breaks (office, or the desk at home); other places keep only check-ins and medicines.</summary>
    public static bool IsWorkPlace(string? place) => place is "birou" or "munca_acasa";

    /// <summary>The newest choice written today in the journal rows (<c>tip = locatie</c>), or null.</summary>
    public static DayMode? Parse(string json, DateTime today)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array) return null;
            DayMode? found = null;
            var day = today.ToString("yyyy-MM-dd");
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < 8) continue;
                string Cell(int i) => row[i].ValueKind == JsonValueKind.String ? row[i].GetString() ?? string.Empty : row[i].ToString();
                if (Cell(4) != "locatie" || !Cell(1).StartsWith(day, StringComparison.Ordinal)) continue;
                var place = Cell(6).Trim();
                var comment = Cell(7);
                var at = comment.IndexOf(':');
                var notify = (at >= 0 ? comment[(at + 1)..] : comment).Trim();
                if (place is "birou" or "munca_acasa" or "acasa" or "liber") found = new DayMode(place, notify.Length == 0 ? "telefon" : notify);
            }
            return found;
        }
        catch (JsonException) { return null; }
    }
}

/// <summary>When a check-in is due and how often it comes back.</summary>
public static class RehabCheckins
{
    public const string Morning = "checkin_dimineata";
    public const string Evening = "checkin_seara";

    /// <summary>Snooze choices on the check-in card, in minutes (weekends do not follow the weekday schedule).</summary>
    public static readonly IReadOnlyList<int> SnoozeMinutes = [5, 15, 30, 60];

    public static string Slot(DateTime day, bool evening) => $"{day:yyyy-MM-dd}|{(evening ? Evening : Morning)}";

    private static TimeSpan Parse(string text, TimeSpan fallback) =>
        TimeSpan.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, out var t) && t >= TimeSpan.Zero && t < TimeSpan.FromDays(1) ? t : fallback;

    /// <summary>
    /// The slot that is due now and still unanswered: the evening one from its time on, otherwise the morning one from its
    /// time on. Null before the morning time, or when that slot was already answered (here or on another device).
    /// </summary>
    public static (string Slot, bool Evening)? Due(DateTime now, RehabSettings s, Func<string, bool> answered)
    {
        var morning = Parse(s.MorningTime, TimeSpan.FromHours(9));
        var evening = Parse(s.EveningTime, TimeSpan.FromHours(21));
        bool isEvening = now.TimeOfDay >= evening;
        if (!isEvening && now.TimeOfDay < morning) return null;
        var slot = Slot(now, isEvening);
        return answered(slot) ? null : (slot, isEvening);
    }

    public static bool ShouldShow(DateTime now, DateTime? lastShown, int repeatMinutes) =>
        lastShown is null || now - lastShown.Value >= TimeSpan.FromMinutes(Math.Clamp(repeatMinutes, 1, 120));
}
