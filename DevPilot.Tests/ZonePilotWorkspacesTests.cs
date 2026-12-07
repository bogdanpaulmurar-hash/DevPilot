using DevPilot.Core.Integrations;
using DevPilot.Core.Presets;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class ZonePilotWorkspacesTests
{
    private static ZonePilotWorkspace Sample(string name = "Mail and notes") => new()
    {
        Id = "ws-1",
        Name = name,
        LayoutId = "columns-3",
        Monitor = "2",
        Entries =
        [
            new() { Process = "OUTLOOK.EXE", Zone = 1 },
            new() { Process = "chrome", TitleContains = " Docs ", Zone = 2 },
        ],
    };

    [Fact]
    public void Arrange_arguments_quote_the_name()
    {
        Assert.Equal("workspace Focus", ZonePilotWorkspaces.ArrangeArguments("Focus"));
        Assert.Equal("workspace \"Mail and notes\"", ZonePilotWorkspaces.ArrangeArguments(" Mail and notes "));
    }

    [Fact]
    public void Clean_fixes_names_ids_entries_and_zones()
    {
        var list = ZonePilotWorkspaces.Clean(
        [
            new ZonePilotWorkspace { Name = " A ", Entries = [new() { Process = "x.exe", Zone = 0 }, new() { Process = " " }, new() { Process = "y", Zone = 99 }] },
            new ZonePilotWorkspace { Name = "a" },
            new ZonePilotWorkspace { Name = "" },
        ]);
        var w = Assert.Single(list);
        Assert.Equal("A", w.Name);
        Assert.StartsWith("ws-", w.Id);
        Assert.Equal("primary", w.Monitor);
        Assert.Equal(["x", "y"], w.Entries.Select(e => e.Process));
        Assert.Equal([1, 64], w.Entries.Select(e => e.Zone));
    }

    [Fact]
    public void Clean_caps_the_apps_per_workspace()
    {
        var w = new ZonePilotWorkspace { Name = "Big", Entries = Enumerable.Range(1, 30).Select(i => new ZonePilotWorkspaceEntry { Process = "p" + i, Zone = i }).ToList() };
        Assert.Equal(ZonePilotWorkspace.MaxEntries, Assert.Single(ZonePilotWorkspaces.Clean([w])).Entries.Count);
    }

    [Fact]
    public void Settings_round_trip_keeps_other_values()
    {
        var s = ZonePilotSettings.Parse("""{ "language": "ro", "customLayouts": [], "Workspaces": [ { "id": "old", "name": "Old", "entries": [] } ] }""");
        Assert.Equal("Old", Assert.Single(s.Workspaces()).Name);

        s.SetWorkspaces(ZonePilotWorkspaces.Clean([Sample()]));
        var again = ZonePilotSettings.Parse(s.ToJson());
        var w = Assert.Single(again.Workspaces());
        Assert.Equal("Mail and notes", w.Name);
        Assert.Equal("columns-3", w.LayoutId);
        Assert.Equal("2", w.Monitor);
        Assert.Equal(2, w.Entries.Count);
        Assert.Equal("OUTLOOK", w.Entries[0].Process);
        Assert.Equal("Docs", w.Entries[1].TitleContains);
        Assert.Contains("\"language\": \"ro\"", again.ToJson());
        Assert.DoesNotContain("\"old\"", again.ToJson());
    }

    [Fact]
    public void Missing_workspaces_read_as_empty()
    {
        Assert.Empty(ZonePilotSettings.Empty().Workspaces());
        Assert.Empty(ZonePilotSettings.Parse("{}").Workspaces());
    }

    [Fact]
    public void SyncActions_adds_replaces_and_removes_only_its_own()
    {
        var tool = new ToolEntry { Name = "ZonePilot", Actions = ToolPresets.ZonePilot.Actions().ToList() };
        var before = tool.Actions.Count;

        Assert.True(ZonePilotWorkspaces.SyncActions(tool, [Sample(), Sample("Dev")]));
        var generated = tool.Actions.Where(a => a.Section == ZonePilotWorkspaces.ActionSection).ToList();
        Assert.Equal(3, generated.Count); // two actions and a separator
        Assert.Equal("workspace \"Mail and notes\"", generated[0].Arguments);
        Assert.Equal("workspace Dev", generated[1].Arguments);
        Assert.Equal(ActionKind.Separator, generated[2].Kind);
        // before the Control section
        Assert.True(tool.Actions.IndexOf(generated[0]) < tool.Actions.FindIndex(a => a.Section == "Control"));

        Assert.False(ZonePilotWorkspaces.SyncActions(tool, [Sample(), Sample("Dev")])); // unchanged
        Assert.True(ZonePilotWorkspaces.SyncActions(tool, [Sample("Dev")]));
        Assert.Equal(2, tool.Actions.Count(a => a.Section == ZonePilotWorkspaces.ActionSection));

        Assert.True(ZonePilotWorkspaces.SyncActions(tool, []));
        Assert.Equal(before, tool.Actions.Count);
    }
}
