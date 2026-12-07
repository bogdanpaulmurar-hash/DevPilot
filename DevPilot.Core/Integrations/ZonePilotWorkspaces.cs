using System.Diagnostics;
using System.Text.Json.Nodes;
using DevPilot.Core.Launch;
using DevPilot.Models;

namespace DevPilot.Core.Integrations;

/// <summary>One application of a ZonePilot workspace: a program (and optionally a title filter) and its zone number.</summary>
public sealed class ZonePilotWorkspaceEntry
{
    public string Process { get; set; } = string.Empty;
    public string TitleContains { get; set; } = string.Empty;
    /// <summary>1-based zone number.</summary>
    public int Zone { get; set; } = 1;
}

/// <summary>A saved arrangement stored in ZonePilot's settings.json (<c>workspaces</c>).</summary>
public sealed class ZonePilotWorkspace
{
    public const int MaxEntries = 16;
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    /// <summary>Layout applied to the monitor first; empty keeps the monitor's layout.</summary>
    public string LayoutId { get; set; } = string.Empty;
    /// <summary><c>primary</c>, a 1-based index or a monitor key.</summary>
    public string Monitor { get; set; } = "primary";
    public List<ZonePilotWorkspaceEntry> Entries { get; set; } = [];
}

/// <summary>Helpers around ZonePilot workspaces: hub actions, names, and the list of programs with a window.</summary>
public static class ZonePilotWorkspaces
{
    /// <summary>Section of the generated actions on the ZonePilot entry (the hub groups by it).</summary>
    public const string ActionSection = "Workspaces";

    /// <summary>Arguments for <c>ZonePilot workspace "&lt;name&gt;"</c>.</summary>
    public static string ArrangeArguments(string name) => $"workspace {CommandLineText.Quote(name.Trim())}";

    /// <summary>Normalises a program name the way ZonePilot does: no <c>.exe</c>, trimmed.</summary>
    public static string NormalizeProcess(string? name)
    {
        var n = (name ?? string.Empty).Trim();
        return n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n[..^4] : n;
    }

    /// <summary>
    /// Cleans the list the way ZonePilot would on load: trimmed unique names, valid entries, zone 1..64, at most 16 apps.
    /// Entries without a program and workspaces without a name are dropped.
    /// </summary>
    public static List<ZonePilotWorkspace> Clean(IEnumerable<ZonePilotWorkspace> workspaces)
    {
        var result = new List<ZonePilotWorkspace>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var w in workspaces)
        {
            var name = (w.Name ?? string.Empty).Trim();
            if (name.Length == 0 || !names.Add(name)) continue;
            w.Name = name;
            var id = (w.Id ?? string.Empty).Trim();
            while (id.Length == 0 || !ids.Add(id)) id = "ws-" + Guid.NewGuid().ToString("N")[..8];
            w.Id = id;
            w.LayoutId = (w.LayoutId ?? string.Empty).Trim();
            w.Monitor = string.IsNullOrWhiteSpace(w.Monitor) ? "primary" : w.Monitor.Trim();
            w.Entries = (w.Entries ?? [])
                .Where(e => NormalizeProcess(e.Process).Length > 0)
                .Select(e => new ZonePilotWorkspaceEntry
                {
                    Process = NormalizeProcess(e.Process),
                    TitleContains = (e.TitleContains ?? string.Empty).Trim(),
                    Zone = Math.Clamp(e.Zone, 1, 64),
                })
                .Take(ZonePilotWorkspace.MaxEntries)
                .ToList();
            result.Add(w);
        }
        return result;
    }

    /// <summary>
    /// Replaces the generated "Workspaces" actions of the ZonePilot entry with one action per workspace
    /// (<c>workspace "&lt;name&gt;"</c>), placed before the "Control" section, else at the end. Other actions are untouched.
    /// Returns true when the list changed.
    /// </summary>
    public static bool SyncActions(ToolEntry tool, IReadOnlyList<ZonePilotWorkspace> workspaces)
    {
        var before = Signature(tool.Actions);
        tool.Actions.RemoveAll(a => a.Section == ActionSection);

        var generated = new List<ToolAction>();
        foreach (var w in workspaces)
        {
            generated.Add(new ToolAction
            {
                Label = w.Name,
                Glyph = "E8A0",
                Kind = ActionKind.Arguments,
                Arguments = ArrangeArguments(w.Name),
                Section = ActionSection,
            });
        }
        if (generated.Count > 0)
        {
            generated.Add(new ToolAction { Kind = ActionKind.Separator, Section = ActionSection });
            var at = tool.Actions.FindIndex(a => a.Section == "Control");
            if (at < 0) at = tool.Actions.Count;
            tool.Actions.InsertRange(at, generated);
        }
        return before != Signature(tool.Actions);
    }

    private static string Signature(IEnumerable<ToolAction> actions) =>
        string.Join("|", actions.Select(a => $"{a.Kind}:{a.Section}:{a.Label}:{a.Arguments}"));

    // ── JSON ─────────────────────────────────────────────────────────────

    public static List<ZonePilotWorkspace> Read(JsonNode? array)
    {
        var list = new List<ZonePilotWorkspace>();
        if (array is not JsonArray arr) return list;
        foreach (var o in arr.OfType<JsonObject>())
        {
            var w = new ZonePilotWorkspace
            {
                Id = Str(o, "id"),
                Name = Str(o, "name"),
                LayoutId = Str(o, "layoutId"),
                Monitor = Str(o, "monitor") is { Length: > 0 } m ? m : "primary",
            };
            if (Find(o, "entries") is JsonArray entries)
            {
                foreach (var e in entries.OfType<JsonObject>())
                {
                    var zone = Find(e, "zone") is JsonValue zv && zv.TryGetValue<int>(out var z) ? z : 1;
                    w.Entries.Add(new ZonePilotWorkspaceEntry { Process = Str(e, "process"), TitleContains = Str(e, "titleContains"), Zone = zone });
                }
            }
            list.Add(w);
        }
        return list;
    }

    public static JsonArray Write(IEnumerable<ZonePilotWorkspace> workspaces)
    {
        var arr = new JsonArray();
        foreach (var w in workspaces)
        {
            var entries = new JsonArray();
            foreach (var e in w.Entries)
                entries.Add(new JsonObject { ["process"] = e.Process, ["titleContains"] = e.TitleContains, ["zone"] = e.Zone });
            arr.Add(new JsonObject
            {
                ["id"] = w.Id,
                ["name"] = w.Name,
                ["layoutId"] = w.LayoutId,
                ["monitor"] = w.Monitor,
                ["entries"] = entries,
            });
        }
        return arr;
    }

    private static JsonNode? Find(JsonObject o, string name) =>
        o.FirstOrDefault(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    private static string Str(JsonObject o, string name) =>
        Find(o, name) is JsonValue v && v.TryGetValue<string>(out var s) ? s ?? string.Empty : string.Empty;

    // ── Running programs ─────────────────────────────────────────────────

    /// <summary>Names (without .exe) of programs that currently have a titled window, sorted, for the "pick an app" list.</summary>
    public static IReadOnlyList<string> RunningApps()
    {
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (p.MainWindowHandle != IntPtr.Zero && p.MainWindowTitle.Length > 0) names.Add(p.ProcessName);
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
            {
                // The process ended or is not accessible: skip it.
            }
            finally
            {
                p.Dispose();
            }
        }
        names.Remove("DevPilot");
        return names.ToList();
    }
}
