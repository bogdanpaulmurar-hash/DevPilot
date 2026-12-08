using DevPilot.Core.Config;
using DevPilot.Core.Hub;
using DevPilot.Core.Presets;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class ToolClickTests
{
    private static ToolAction Args(string label, string args, bool primary = false) =>
        new() { Label = label, Kind = ActionKind.Arguments, Arguments = args, Primary = primary };

    [Fact]
    public void Without_a_primary_action_the_click_starts_the_tool()
    {
        var tool = new ToolEntry { Name = "X", Actions = [Args("A", "a")] };
        Assert.Null(ToolClick.PrimaryAction(tool));
    }

    [Fact]
    public void Primary_action_is_the_first_marked_one_and_never_a_separator()
    {
        var tool = new ToolEntry
        {
            Actions = [new ToolAction { Kind = ActionKind.Separator, Primary = true }, Args("A", "a"), Args("B", "b", primary: true), Args("C", "c", primary: true)],
        };
        Assert.Equal("B", ToolClick.PrimaryAction(tool)!.Label);
    }

    [Fact]
    public void MarkPrimary_marks_the_matching_action()
    {
        var tool = new ToolEntry { Name = "X", Actions = [Args("A", "a"), Args("Split", " Split ")] };
        ToolClick.MarkPrimary(tool, "split");
        Assert.Equal("Split", ToolClick.PrimaryAction(tool)!.Label);
        Assert.Equal(2, tool.Actions.Count);
    }

    [Fact]
    public void MarkPrimary_adds_an_action_when_none_matches()
    {
        var tool = new ToolEntry { Name = "X", Actions = [Args("A", "a")] };
        ToolClick.MarkPrimary(tool, "split");
        var primary = Assert.IsType<ToolAction>(ToolClick.PrimaryAction(tool));
        Assert.Same(tool.Actions[0], primary);
        Assert.Equal("split", primary.Arguments);
        Assert.Equal("X", primary.Label);
    }

    [Fact]
    public void MarkPrimary_keeps_an_existing_primary_and_ignores_empty_arguments()
    {
        var tool = new ToolEntry { Actions = [Args("A", "a", primary: true), Args("Split", "split")] };
        ToolClick.MarkPrimary(tool, "split");
        Assert.Equal("A", ToolClick.PrimaryAction(tool)!.Label);

        var plain = new ToolEntry { Actions = [Args("A", "a")] };
        ToolClick.MarkPrimary(plain, "  ");
        Assert.Null(ToolClick.PrimaryAction(plain));
        Assert.Single(plain.Actions);
    }

    [Fact]
    public void Manifest_primaryArguments_and_primary_flag_are_read()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var path = Path.Combine(dir, ToolManifest.FileName);
            File.WriteAllText(path, """
                { "name": "Z", "primaryArguments": "split",
                  "actions": [ { "label": "Manager", "kind": "Arguments", "arguments": "manager" },
                               { "label": "Split", "kind": "Arguments", "arguments": "split" } ] }
                """);
            var tool = new ToolEntry();
            ToolManifest.Load(path).ApplyTo(tool);
            Assert.Equal("Split", ToolClick.PrimaryAction(tool)!.Label);

            File.WriteAllText(path, """
                { "actions": [ { "label": "Manager", "kind": "Arguments", "arguments": "manager", "primary": true },
                               { "label": "Split", "kind": "Arguments", "arguments": "split" } ],
                  "primaryArguments": "split" }
                """);
            var flagged = new ToolEntry();
            ToolManifest.Load(path).ApplyTo(flagged);
            Assert.Equal("Manager", ToolClick.PrimaryAction(flagged)!.Label);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Old_manifest_without_the_new_fields_keeps_the_start_click()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var path = Path.Combine(dir, ToolManifest.FileName);
            File.WriteAllText(path, """{ "actions": [ { "label": "Settings", "kind": "Arguments", "arguments": "settings" } ] }""");
            var tool = new ToolEntry();
            ToolManifest.Load(path).ApplyTo(tool);
            Assert.Null(ToolClick.PrimaryAction(tool));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void ZonePilot_preset_clicks_into_split()
    {
        var actions = ToolPresets.ZonePilot.Actions();
        var tool = new ToolEntry { Preset = ToolPresets.ZonePilot.Key, Actions = actions };
        var primary = ToolClick.PrimaryAction(tool)!;
        Assert.Equal("split", primary.Arguments);
        Assert.Contains(actions, a => a.Arguments == "manager" && a.Featured);
        Assert.Contains(actions, a => a.Arguments == "release");
    }

    [Fact]
    public void Old_ZonePilot_entries_get_the_split_actions_once()
    {
        var editor = new ToolAction { Label = "Editor", Kind = ActionKind.Arguments, Arguments = "editor", Featured = true };
        var tool = new ToolEntry { Preset = ToolPresets.ZonePilot.Key, Actions = [editor, Args("Settings", "settings")] };

        Assert.True(ToolPresets.UpgradeZonePilotActions(tool));
        Assert.Equal("split", tool.Actions[0].Arguments);
        Assert.Equal("split", ToolClick.PrimaryAction(tool)!.Arguments);
        Assert.False(editor.Featured);
        Assert.Contains(editor, tool.Actions);
        var count = tool.Actions.Count;

        Assert.False(ToolPresets.UpgradeZonePilotActions(tool));
        Assert.Equal(count, tool.Actions.Count);
    }

    [Fact]
    public void Upgrade_respects_a_primary_the_user_chose_and_other_tools()
    {
        var tool = new ToolEntry { Preset = ToolPresets.ZonePilot.Key, Actions = [Args("Editor", "editor", primary: true)] };
        ToolPresets.UpgradeZonePilotActions(tool);
        Assert.Equal("editor", ToolClick.PrimaryAction(tool)!.Arguments);

        var other = new ToolEntry { Preset = "screenpilot", Actions = [Args("A", "a")] };
        Assert.False(ToolPresets.UpgradeZonePilotActions(other));
        Assert.Single(other.Actions);
    }

    [Fact]
    public void Normalizer_upgrades_ZonePilot_entries()
    {
        var s = new AppSettings();
        s.Tools.Add(new ToolEntry { Name = "ZonePilot", Preset = ToolPresets.ZonePilot.Key, Actions = [Args("Settings", "settings")] });
        Normalizer.Normalize(s);
        Assert.Contains(s.Tools[0].Actions, a => a.Arguments == "split" && a.Primary);
    }
}
