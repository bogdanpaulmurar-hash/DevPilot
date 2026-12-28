using System.Text.Json;

namespace DevPilot.Core.Rehab;

/// <summary>A pain zone on the back of the body. Names are the ones the phone app writes, so both read alike.</summary>
public sealed record PainZone(int Id, string Name, bool Left, bool Right, string English = "")
{
    /// <summary>The name to show on screen: English unless the break language is Romanian. The journal always gets <see cref="Name"/>.</summary>
    public string Label(string? language) => string.Equals(language, "ro", StringComparison.OrdinalIgnoreCase) || English.Length == 0 ? Name : English;
}

/// <summary>The zones and the journal text for pain and numbness, in the format of the phone app.</summary>
public static class RehabBody
{
    public static readonly IReadOnlyList<PainZone> PainZones =
    [
        new(1, "spate sus", false, false, "upper back"),
        new(2, "lombar stânga", true, false, "lower back, left"),
        new(3, "lombar dreapta", false, true, "lower back, right"),
        new(4, "centru lombar / sacru", false, false, "lower back centre / sacrum"),
        new(5, "fesă stângă", true, false, "buttock, left"),
        new(6, "fesă dreaptă", false, true, "buttock, right"),
        new(7, "coapsă spate stânga", true, false, "thigh back, left"),
        new(8, "coapsă exterior stânga", true, false, "thigh outer side, left"),
        new(9, "coapsă spate dreapta", false, true, "thigh back, right"),
        new(10, "coapsă exterior dreapta", false, true, "thigh outer side, right"),
        new(11, "spatele genunchiului stâng", true, false, "back of the knee, left"),
        new(12, "spatele genunchiului drept", false, true, "back of the knee, right"),
        new(13, "gambă spate stânga", true, false, "calf back, left"),
        new(14, "gambă exterior stânga", true, false, "calf outer side, left"),
        new(15, "gambă spate dreapta", false, true, "calf back, right"),
        new(16, "gambă exterior dreapta", false, true, "calf outer side, right"),
        new(17, "gleznă / călcâi stânga", true, false, "ankle / heel, left"),
        new(18, "gleznă / călcâi dreapta", false, true, "ankle / heel, right"),
        new(19, "talpă / picior stânga", true, false, "sole / foot, left"),
        new(20, "talpă / picior dreapta", false, true, "sole / foot, right"),
    ];

    /// <summary>"1 talpă: haluce, 14 lateral: gleznă (maleola)" (ids ascending, as the phone writes them), or "nespecificat".</summary>
    public static string FootZoneNames(IEnumerable<int>? ids)
    {
        List<string> chosen = ids is null ? [] : FootFigure.Spots.Where(s => ids.Contains(s.Id)).Select(s => $"{s.Id} {s.Name}").ToList();
        return chosen.Count == 0 ? "nespecificat" : string.Join(", ", chosen);
    }

    public const string Left = "stânga";
    public const string Right = "dreapta";

    /// <summary>"zone durere: 4 centru lombar / sacru, 5 fesă stângă" (ids in the order of the list; "nespecificat" when none).</summary>
    public static string PainSummary(IEnumerable<int> ids)
    {
        var chosen = PainZones.Where(z => ids.Contains(z.Id)).Select(z => $"{z.Id} {z.Name}").ToList();
        return "zone durere: " + (chosen.Count == 0 ? "nespecificat" : string.Join(", ", chosen));
    }

    /// <summary>"stânga; zone: nespecificat; nivel 5/10", as the phone writes it without foot zones.</summary>
    public static string NumbnessSummary(string? side, int? level, IEnumerable<int>? zones = null) =>
        (side is Left or Right ? side : "nespecificat") + "; zone: " + FootZoneNames(zones) + (level is { } l ? $"; nivel {Math.Clamp(l, 0, 10)}/10" : string.Empty);
}

/// <summary>One medicine of the plan (the "medicamente" tab). Only what the check-in needs.</summary>
public sealed record RehabMed(string Name, string Moment, bool Prn, bool InCheckin, string Until)
{
    private IEnumerable<string> Moments => Prn ? ["la nevoie"] : Moment.Split('+').Select(m => m.Trim()).Where(m => m.Length > 0);

    public bool Active(DateOnly today) => Until.Length == 0 || !DateOnly.TryParse(Until, out var d) || d >= today;

    /// <summary>The name written in the journal; a medicine taken twice a day has a second key for the evening.</summary>
    public string Key(bool evening) => !Prn && Moments.Count() > 1 && evening ? $"{Name} (seara)" : Name;

    /// <summary>Asked at this check-in: active, marked for check-ins, and its moment is morning / evening (or as needed).</summary>
    public bool Asked(bool evening, DateOnly today) => Active(today) && InCheckin && (Prn || Moments.Contains(evening ? "seara" : "dimineata"));
}

public static class RehabMeds
{
    /// <summary>The medicines of <c>what=meds</c>.</summary>
    public static IReadOnlyList<RehabMed> Parse(string json)
    {
        var list = new List<RehabMed>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("meds", out var rows) || rows.ValueKind != JsonValueKind.Array) return list;
            foreach (var o in rows.EnumerateArray())
            {
                if (o.ValueKind != JsonValueKind.Object) continue;
                string Get(string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? string.Empty : string.Empty;
                var name = Get("nume").Trim();
                if (name.Length == 0) continue;
                var moment = Get("moment").ToLowerInvariant().Replace("dimineață", "dimineata").Replace("seară", "seara");
                bool prn = Get("la_nevoie") == "da" || moment == "la nevoie";
                bool inCheckin = Get("in_checkin") switch { "da" => true, "nu" => false, _ => !prn };
                var until = Get("pana_la");
                list.Add(new RehabMed(name, moment, prn, inCheckin, System.Text.RegularExpressions.Regex.IsMatch(until, @"^\d{4}-\d{2}-\d{2}$") ? until : string.Empty));
            }
        }
        catch (JsonException) { }
        return list;
    }

    /// <summary>The journal names to offer at this check-in, minus the ones already taken today.</summary>
    public static IReadOnlyList<string> ForCheckin(IEnumerable<RehabMed> meds, bool evening, DateOnly today, ISet<string> takenToday) =>
        meds.Where(m => m.Asked(evening, today)).Select(m => m.Key(evening)).Where(k => !takenToday.Contains(k)).Distinct().ToList();
}
