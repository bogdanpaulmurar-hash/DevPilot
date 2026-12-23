using System.Globalization;
using System.Text.Json;

namespace DevPilot.Core.Rehab;

/// <summary>One day of the shared journal, as the phone app and the laptops wrote it.</summary>
public sealed record RehabDay(DateOnly Day, IReadOnlyList<int> Pains, int Exercises, int Skips, int Meds, string Steps)
{
    public double? AveragePain => Pains.Count == 0 ? null : Math.Round(Pains.Average(), 1);
    public int? MaxPain => Pains.Count == 0 ? null : Pains.Max();
}

/// <summary>Reads the journal rows (the answer of a plain <c>limit=N</c> read) into per-day summaries. Holds no health text.</summary>
public static class RehabJournal
{
    /// <summary>Entry type of a pain note (the phone app writes the same).</summary>
    public const string PainType = "durere";

    /// <summary>
    /// The last <paramref name="days"/> days that have rows, newest first. Pain comes from pain notes and from the
    /// check-ins; exercises count distinct codes; skips and medicines are counted per row / per distinct name.
    /// </summary>
    public static IReadOnlyList<RehabDay> ParseDays(string json, DateTime now, int days)
    {
        var from = DateOnly.FromDateTime(now).AddDays(-(Math.Max(days, 1) - 1));
        var map = new Dictionary<DateOnly, (List<int> Pains, HashSet<string> Ex, int Skips, HashSet<string> Meds, string Steps)>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array) return [];
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < 8) continue;
                string Cell(int i) => row[i].ValueKind == JsonValueKind.String ? row[i].GetString() ?? string.Empty : row[i].ToString();
                var dateText = Cell(1);
                if (dateText.Length < 10 || !DateOnly.TryParseExact(dateText[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) || day < from) continue;
                if (!map.TryGetValue(day, out var d)) d = ([], [], 0, [], string.Empty);
                var value = Cell(6).Trim();
                switch (Cell(4))
                {
                    case PainType or RehabCheckins.Morning or RehabCheckins.Evening:
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) && p is >= 0 and <= 10) d.Pains.Add(p);
                        break;
                    case "exercitiu": if (value.Length > 0) d.Ex.Add(value); break;
                    case "skip": d = d with { Skips = d.Skips + 1 }; break;
                    case "medicament": if (value.Length > 0) d.Meds.Add(value); break;
                    case "pasi": if (value.Length > 0) d = d with { Steps = value }; break;
                }
                map[day] = d;
            }
        }
        catch (JsonException) { return []; }
        return map.OrderByDescending(k => k.Key)
            .Select(k => new RehabDay(k.Key, k.Value.Pains, k.Value.Ex.Count, k.Value.Skips, k.Value.Meds.Count, k.Value.Steps))
            .ToList();
    }

    /// <summary>The medicines (journal names) already ticked on <paramref name="day"/>, on any device.</summary>
    public static ISet<string> MedsTaken(string json, DateOnly day)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array) return set;
            var text = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < 8) continue;
                string Cell(int i) => row[i].ValueKind == JsonValueKind.String ? row[i].GetString() ?? string.Empty : row[i].ToString();
                if (Cell(4) == "medicament" && Cell(1).StartsWith(text, StringComparison.Ordinal) && Cell(6).Trim() is { Length: > 0 } v) set.Add(v);
            }
        }
        catch (JsonException) { }
        return set;
    }

    /// <summary>"Wed 23 Dec: pain 4 (highest 6) · 5 exercises · 1 skipped · 3 medicines · 4200 steps".</summary>
    public static string Describe(RehabDay d)
    {
        var parts = new List<string>();
        if (d.AveragePain is { } avg) parts.Add($"pain {avg.ToString("0.#", CultureInfo.InvariantCulture)} (highest {d.MaxPain})");
        if (d.Exercises > 0) parts.Add($"{d.Exercises} exercise{(d.Exercises == 1 ? "" : "s")}");
        if (d.Skips > 0) parts.Add($"{d.Skips} skipped");
        if (d.Meds > 0) parts.Add($"{d.Meds} medicine{(d.Meds == 1 ? "" : "s")}");
        if (d.Steps.Length > 0) parts.Add($"{d.Steps} steps");
        return d.Day.ToString("ddd d MMM", CultureInfo.InvariantCulture) + ": " + (parts.Count == 0 ? "nothing recorded" : string.Join(" · ", parts));
    }
}
