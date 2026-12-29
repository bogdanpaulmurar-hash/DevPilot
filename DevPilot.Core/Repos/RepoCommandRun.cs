using DevPilot.Core.Interfaces;
using DevPilot.Models;

namespace DevPilot.Core.Repos;

public enum RepoCommandStatus
{
    /// <summary>Finished with exit code 0.</summary>
    Succeeded,
    /// <summary>Finished with a non-zero exit code.</summary>
    Failed,
    TimedOut,
    /// <summary>cmd.exe could not be started.</summary>
    StartFailed,
    /// <summary>Opened in its own console window; DevPilot does not wait for it.</summary>
    Started,
    /// <summary>Another action is already running on this repository.</summary>
    Busy,
    /// <summary>Nothing was done on purpose (for example an update stopped by uncommitted changes).</summary>
    Skipped,
    /// <summary>The main step worked, but another copy (for example the cloud copy) could not be pulled.</summary>
    Partial,
}

public sealed record RepoCommandResult(string Path, string Name, RepoCommandStatus Status, int ExitCode, string OutputTail, DateTime At, bool ShowAllLines = false)
{
    public bool IsOk => Status is RepoCommandStatus.Succeeded or RepoCommandStatus.Started;

    /// <summary>Everything the action printed, step by step as in a console (empty = use <see cref="OutputTail"/>).</summary>
    public string FullOutput { get; init; } = string.Empty;

    /// <summary>The text for the "full output" window: a heading with the outcome, then the console text.</summary>
    public string Transcript => RepoOutput.Compose($"{Name} · {StatusText} · {At:g}", FullOutput.Length > 0 ? FullOutput : OutputTail);

    public string StatusText => Status switch
    {
        RepoCommandStatus.Succeeded => "Done",
        RepoCommandStatus.Failed => ExitCode > 0 ? $"Failed (exit code {ExitCode})" : "Failed",
        RepoCommandStatus.TimedOut => "Timed out",
        RepoCommandStatus.StartFailed => "Could not start",
        RepoCommandStatus.Started => "Opened in a window",
        RepoCommandStatus.Skipped => "Skipped",
        RepoCommandStatus.Partial => "Partial",
        _ => "Busy",
    };

    /// <summary>One short line for a row or a notification: the last line of output, or the status.</summary>
    public string Message
    {
        get
        {
            var last = RepoCommandRunner.LastLines(OutputTail, 1);
            return last.Length > 0 ? last : StatusText;
        }
    }
}

/// <summary>Builds the cmd.exe call for a repository command and turns its outcome into a result.</summary>
public static class RepoCommandRunner
{
    public const int MaxOutputChars = 8000;
    public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The arguments for cmd.exe. Hidden: <c>/d /s /c "line"</c> (runs and exits). Window: <c>/d /s /k "line"</c>
    /// (the window stays open, so an error can be read). <c>/s</c> removes exactly the outer quotes, so quotes inside the line are kept.
    /// </summary>
    public static string Arguments(RepoCommand c) =>
        $"/d /s {(c.Mode == RepoCommandMode.Window ? "/k" : "/c")} \"{c.CommandLine.Trim()}\"";

    public static RepoCommandResult ToResult(string repo, string name, CommandRun run, DateTime at)
    {
        var tail = Tail(run.Output);
        if (run.ExitCode != 0 && NeedsSignIn(run.Output))
            tail += "\n→ This command needs a sign-in that cannot be asked in a hidden run. Run it once with \"In a window\" (or sign in to git for this remote).";
        if (run.StartError is not null) return new(repo, name, RepoCommandStatus.StartFailed, -1, run.StartError, at);
        if (run.Started) return new(repo, name, RepoCommandStatus.Started, 0, string.Empty, at);
        if (run.TimedOut) return new(repo, name, RepoCommandStatus.TimedOut, -1, tail, at);
        return new(repo, name, run.ExitCode == 0 ? RepoCommandStatus.Succeeded : RepoCommandStatus.Failed, run.ExitCode, tail, at);
    }

    /// <summary>git gave up because it needed a password or sign-in and prompts are off.</summary>
    public static bool NeedsSignIn(string? output) =>
        !string.IsNullOrEmpty(output)
        && (output.Contains("terminal prompts disabled", StringComparison.OrdinalIgnoreCase)
            || output.Contains("Cannot prompt because user interactivity has been disabled", StringComparison.OrdinalIgnoreCase)
            || output.Contains("Authentication failed", StringComparison.OrdinalIgnoreCase));

    /// <summary>Keeps the end of the output (where errors are), cut at a line start when possible.</summary>
    public static string Tail(string? output, int max = MaxOutputChars)
    {
        if (string.IsNullOrEmpty(output)) return string.Empty;
        var text = output.Replace("\r\n", "\n").TrimEnd();
        if (text.Length <= max) return text;
        text = text[^max..];
        int nl = text.IndexOf('\n');
        return nl >= 0 && nl < text.Length - 1 ? text[(nl + 1)..] : text;
    }

    /// <summary>The last <paramref name="count"/> non-empty lines.</summary>
    public static string LastLines(string? output, int count)
    {
        if (string.IsNullOrWhiteSpace(output)) return string.Empty;
        var lines = output.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToList();
        return string.Join('\n', lines.Skip(Math.Max(0, lines.Count - count)));
    }

    /// <summary>"3 done · 1 failed" for several commands.</summary>
    public static string Summary(IReadOnlyCollection<RepoCommandResult> results)
    {
        int ok = results.Count(r => r.IsOk);
        int bad = results.Count - ok;
        var parts = new List<string>();
        if (ok > 0) parts.Add($"{ok} done");
        if (bad > 0) parts.Add($"{bad} failed");
        return parts.Count == 0 ? "Nothing to run." : string.Join(" · ", parts);
    }
}

/// <summary>Text for the full-output window.</summary>
public static class RepoOutput
{
    public const int MaxChars = 40000;

    /// <summary>"heading", a blank line, then the body (the end is kept when it is too long). Never empty.</summary>
    public static string Compose(string heading, string body)
    {
        body = (body ?? string.Empty).Replace("\r\n", "\n").TrimEnd();
        if (body.Length > MaxChars) body = "…\n" + body[^MaxChars..];
        return body.Length == 0 ? heading + "\n\n(no output)" : heading + "\n\n" + body;
    }

    /// <summary>One step of a transcript: "$ command" and what it printed.</summary>
    public static string Step(string command, string stdOut, string stdErr)
    {
        var parts = new List<string> { "$ " + command };
        if (!string.IsNullOrWhiteSpace(stdOut)) parts.Add(stdOut.Replace("\r\n", "\n").TrimEnd());
        if (!string.IsNullOrWhiteSpace(stdErr)) parts.Add(stdErr.Replace("\r\n", "\n").TrimEnd());
        return string.Join('\n', parts);
    }
}
