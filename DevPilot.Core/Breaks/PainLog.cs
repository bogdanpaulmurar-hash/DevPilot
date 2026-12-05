using System.Text.Json;

namespace DevPilot.Core.Breaks;

/// <summary>One note of how the back feels (0 = no pain, 10 = worst), with the time. No free text.</summary>
public sealed record PainEntry(DateTime At, int Score);

/// <summary>A day of the pain log: how many notes, the average and the highest.</summary>
public sealed record PainDay(DateOnly Day, int Count, double Average, int Max);

/// <summary>Local JSON-lines log of pain notes (<c>breaks-pain.jsonl</c>); never sent anywhere and never part of the repository.</summary>
public sealed class PainLog
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };
    private readonly string _path;
    private readonly object _gate = new();

    public PainLog(string path) => _path = path;

    public string FilePath => _path;

    public event EventHandler? Added;

    /// <summary>Saves a note; the score is kept between 0 and 10.</summary>
    public void Add(int score, DateTime at)
    {
        var entry = new PainEntry(at, Math.Clamp(score, 0, 10));
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllText(_path, JsonSerializer.Serialize(entry, Json) + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        Added?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The days of the last <paramref name="days"/> days that have notes, newest first.</summary>
    public IReadOnlyList<PainDay> Recent(DateTime now, int days)
    {
        var from = DateOnly.FromDateTime(now).AddDays(-(Math.Max(days, 1) - 1));
        var entries = new List<PainEntry>();
        lock (_gate)
        {
            try
            {
                if (File.Exists(_path))
                    foreach (var line in File.ReadLines(_path))
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        try
                        {
                            var e = JsonSerializer.Deserialize<PainEntry>(line, Json);
                            if (e is not null && DateOnly.FromDateTime(e.At) >= from) entries.Add(e);
                        }
                        catch (JsonException) { }
                    }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return Summarize(entries);
    }

    public static IReadOnlyList<PainDay> Summarize(IEnumerable<PainEntry> entries) => entries
        .GroupBy(e => DateOnly.FromDateTime(e.At))
        .OrderByDescending(g => g.Key)
        .Select(g => new PainDay(g.Key, g.Count(), Math.Round(g.Average(e => e.Score), 1), g.Max(e => e.Score)))
        .ToList();

    /// <summary>"Sat 5 Dec: 4 (2 notes, highest 6)" for the page.</summary>
    public static string Describe(PainDay d, string? language) =>
        BreakText.Get(language, "painDay", d.Day.ToString("ddd d MMM", language == BreakText.Romanian
            ? new System.Globalization.CultureInfo("ro-RO") : System.Globalization.CultureInfo.InvariantCulture),
            d.Average.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), d.Count, d.Max);
}
