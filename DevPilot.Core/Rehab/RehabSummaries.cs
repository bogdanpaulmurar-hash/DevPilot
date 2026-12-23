using System.Text.Json;

namespace DevPilot.Core.Rehab;

/// <summary>A daily or weekly summary the sheet's assistant wrote; shown on the Rehab page, never stored by DevPilot.</summary>
public sealed record RehabSummary(string Title, string Text, bool Weekly);

public static class RehabSummaries
{
    /// <summary>The answer of <c>what=rezumat</c>, newest first. Weekly ones have a date starting with "SĂPT" (as the phone app reads them).</summary>
    public static IReadOnlyList<RehabSummary> Parse(string json)
    {
        var list = new List<RehabSummary>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("rezumat", out var rows) || rows.ValueKind != JsonValueKind.Array) return list;
            foreach (var o in rows.EnumerateArray())
            {
                if (o.ValueKind != JsonValueKind.Object) continue;
                string Get(string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? string.Empty : string.Empty;
                var date = Get("data").Trim();
                var text = Get("text").Trim();
                if (text.Length == 0) continue;
                bool weekly = date.StartsWith("SĂPT", StringComparison.OrdinalIgnoreCase) || date.StartsWith("SAPT", StringComparison.OrdinalIgnoreCase);
                var title = weekly ? "Week until " + date[4..].Trim()[..Math.Min(10, date[4..].Trim().Length)] : date[..Math.Min(10, date.Length)];
                list.Add(new RehabSummary(title, text, weekly));
            }
        }
        catch (JsonException) { }
        list.Reverse();
        return list;
    }

    /// <summary>The journal row that asks the sheet to write a summary (the phone app sends the same).</summary>
    public static string RequestJson(bool weekly, string device, DateTime at) =>
        RehabSheet.EntryJson("cerere_rezumat", string.Empty, (weekly ? "saptamanal, " : string.Empty) + $"cerut la {at:HH:mm}", device, at);

    /// <summary>The request that adds an exercise of your own to the sheet; it shows as "extra" (not validated by the physio).</summary>
    public static string NewExerciseJson(string name, string how, IEnumerable<string> contexts) =>
        JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["action"] = "add_exercise",
            ["nume"] = name.Trim(),
            ["descriere"] = how.Trim(),
            ["context"] = string.Join(", ", contexts),
        });
}
