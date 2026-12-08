using DevPilot.Models;

namespace DevPilot.Core.Hub;

/// <summary>
/// What a left click on a tool in the hub does. Without a primary action it starts the tool (as before); with one
/// (an action marked <see cref="ToolAction.Primary"/>, e.g. ZonePilot's <c>split</c>) it runs that action, and the
/// options stay on the right click.
/// </summary>
public static class ToolClick
{
    public static ToolAction? PrimaryAction(ToolEntry tool) =>
        tool.Actions.FirstOrDefault(a => a.Primary && a.Kind != ActionKind.Separator);

    /// <summary>
    /// Applies a manifest's <c>primaryArguments</c>: when no action is primary yet, marks the first Arguments action with
    /// the same arguments, or adds one at the top. Empty arguments change nothing.
    /// </summary>
    public static void MarkPrimary(ToolEntry tool, string? arguments)
    {
        var args = (arguments ?? string.Empty).Trim();
        if (args.Length == 0 || PrimaryAction(tool) is not null) return;
        var match = tool.Actions.FirstOrDefault(a => a.Kind == ActionKind.Arguments
                                                     && string.Equals(a.Arguments.Trim(), args, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
        {
            match.Primary = true;
            return;
        }
        tool.Actions.Insert(0, new ToolAction
        {
            Label = string.IsNullOrWhiteSpace(tool.Name) ? "Open" : tool.Name,
            Kind = ActionKind.Arguments,
            Arguments = args,
            Primary = true,
        });
    }
}
