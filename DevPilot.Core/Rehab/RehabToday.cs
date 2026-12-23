using System.Globalization;
using System.Text.Json;

namespace DevPilot.Core.Rehab;

public enum TodayState { Open, Done, Partial, Skipped }

/// <summary>One line of the "Today" list: a package exercise or a medicine dose.</summary>
public sealed record TodayItem(bool IsMedicine, string Key, string Title, TodayState State);

/// <summary>Builds today's list (physio package, medicines) from the sheet lists and the journal. Holds no health text of its own.</summary>
public static class RehabToday
{
    /// <summary>Every dose due today: one per moment of a scheduled medicine, one for an as-needed one.</summary>
    public static IReadOnlyList<(string Key, string Name)> MedDoses(IEnumerable<RehabMed> meds, DateOnly today)
    {
        var list = new List<(string, string)>();
        foreach (var m in meds.Where(m => m.Active(today)))
        {
            if (m.Prn) { list.Add((m.Name, m.Name + " (as needed)")); continue; }
            var moments = m.Moment.Split('+').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            if (moments.Count == 0) { list.Add((m.Name, m.Name)); continue; }
            foreach (var mo in moments)
                list.Add((moments.Count > 1 && mo == "seara" ? $"{m.Name} (seara)" : m.Name, moments.Count > 1 ? $"{m.Name} ({(mo == "seara" ? "evening" : mo == "dimineata" ? "morning" : mo)})" : m.Name));
        }
        return list.DistinctBy(x => x.Item1).ToList();
    }

    /// <summary>The state of each exercise code today: the last row of the day wins (a later "done" beats an earlier "skipped").</summary>
    public static IReadOnlyDictionary<string, TodayState> ExerciseStates(string journalJson, DateOnly day)
    {
        var map = new Dictionary<string, TodayState>(StringComparer.Ordinal);
        try
        {
            using var doc = JsonDocument.Parse(journalJson);
            if (!doc.RootElement.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array) return map;
            var text = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < 8) continue;
                string Cell(int i) => row[i].ValueKind == JsonValueKind.String ? row[i].GetString() ?? string.Empty : row[i].ToString();
                if (!Cell(1).StartsWith(text, StringComparison.Ordinal)) continue;
                var code = Cell(6).Trim();
                if (code.Length == 0) continue;
                var comment = Cell(7);
                switch (Cell(4))
                {
                    case "exercitiu":
                        if (comment.StartsWith("seria", StringComparison.OrdinalIgnoreCase)) break; // one set of a longer exercise
                        map[code] = comment.Contains("partial", StringComparison.OrdinalIgnoreCase) ? TodayState.Partial : TodayState.Done;
                        break;
                    case "skip": map[code] = TodayState.Skipped; break;
                }
            }
        }
        catch (JsonException) { }
        return map;
    }

    public static IReadOnlyList<TodayItem> Build(IReadOnlyList<RehabExercise> exercises, IReadOnlyList<RehabMed> meds, string? journalJson, DateOnly today)
    {
        var states = journalJson is null ? new Dictionary<string, TodayState>() : ExerciseStates(journalJson, today).ToDictionary(k => k.Key, k => k.Value);
        var taken = journalJson is null ? new HashSet<string>() : RehabJournal.MedsTaken(journalJson, today);
        var items = new List<TodayItem>();
        foreach (var d in MedDoses(meds, today))
            items.Add(new TodayItem(true, d.Key, d.Name, taken.Contains(d.Key) ? TodayState.Done : TodayState.Open));
        foreach (var e in exercises.Where(e => e.Package))
            items.Add(new TodayItem(false, e.Code, e.Name, states.TryGetValue(e.Code, out var s) ? s : TodayState.Open));
        return items;
    }
}
