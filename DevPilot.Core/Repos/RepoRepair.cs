using DevPilot.Core.Interfaces;

namespace DevPilot.Core.Repos;

/// <summary>The ready-made git actions of the Repair menu (one repository copy at a time).</summary>
public enum RepoRepairKind
{
    /// <summary><c>git status</c> and the last commits: where the copy stands.</summary>
    Status,
    /// <summary><c>git fetch</c>: new commits are downloaded, nothing in the working tree changes.</summary>
    Fetch,
    /// <summary><c>git pull --ff-only</c> with a long timeout (a clone on a slow synced drive).</summary>
    PullLong,
    /// <summary><c>git checkout</c> of the main branch of the remote.</summary>
    CheckoutDefault,
    /// <summary>Deletes stale <c>*.lock</c> files in <c>.git</c> (only when no git process runs).</summary>
    RemoveLocks,
    /// <summary>Makes the branch equal to origin. Throws away uncommitted changes; local commits stay on a backup branch. Asked first.</summary>
    ResetToOrigin,
}

/// <summary>What went wrong with the last action of a repository, as far as the Repair menu can tell.</summary>
[Flags]
public enum RepoProblem
{
    None = 0,
    TimedOut = 1,
    Diverged = 2,
    NoUpstream = 4,
    Offline = 8,
    WrongBranch = 16,
    Syncing = 32,
    Other = 64,
    /// <summary>git cannot write because a lock file exists or the index is not writable.</summary>
    Locked = 128,
}

/// <summary>Picks the repairs worth showing first, and runs them. Output never goes beyond what git printed.</summary>
public static class RepoRepairs
{
    public static readonly TimeSpan QuickTimeout = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan LongTimeout = TimeSpan.FromMinutes(30);

    public static readonly IReadOnlyList<RepoRepairKind> All =
        [RepoRepairKind.Status, RepoRepairKind.Fetch, RepoRepairKind.PullLong, RepoRepairKind.CheckoutDefault, RepoRepairKind.RemoveLocks, RepoRepairKind.ResetToOrigin];

    public static string Label(RepoRepairKind kind) => kind switch
    {
        RepoRepairKind.Status => "Status",
        RepoRepairKind.Fetch => "Fetch",
        RepoRepairKind.PullLong => "Pull, long timeout",
        RepoRepairKind.CheckoutDefault => "Checkout main",
        RepoRepairKind.RemoveLocks => "Remove git locks",
        _ => "Reset to origin",
    };

    public static string Detail(RepoRepairKind kind) => kind switch
    {
        RepoRepairKind.Status => "git status",
        RepoRepairKind.Fetch => "git fetch",
        RepoRepairKind.PullLong => "ff-only, 30 min",
        RepoRepairKind.CheckoutDefault => "switch branch",
        RepoRepairKind.RemoveLocks => "stale .lock files",
        _ => "asks first",
    };

    /// <summary>The problem, read from the status line and message of the last action.</summary>
    public static RepoProblem Detect(string? text, bool wrongBranch)
    {
        var p = wrongBranch ? RepoProblem.WrongBranch : RepoProblem.None;
        if (string.IsNullOrWhiteSpace(text)) return p;
        bool Has(string s) => text.Contains(s, StringComparison.OrdinalIgnoreCase);
        if (Has("timed out") || Has("did not finish in time")) p |= RepoProblem.TimedOut;
        if (Has("diverged") || Has("fast-forward is not possible")) p |= RepoProblem.Diverged;
        if (Has("does not track a remote branch") || Has("no upstream")) p |= RepoProblem.NoUpstream;
        if (Has("cannot be reached") || Has("remote unreachable")) p |= RepoProblem.Offline;
        if (Has("still syncing") || Has("still seems to write")) p |= RepoProblem.Syncing;
        if (Has(".lock': File exists") || Has("index.lock") || Has("could not write index") || Has("another git process")
            || Has("unable to write new index") || Has("unable to create") && Has(".lock")) p |= RepoProblem.Locked;
        return p;
    }

    /// <summary>The repairs that fit the problem, best first. Empty when nothing is wrong.</summary>
    public static IReadOnlyList<RepoRepairKind> Suggest(RepoProblem problem)
    {
        var list = new List<RepoRepairKind>();
        void Add(params RepoRepairKind[] kinds) { foreach (var k in kinds) if (!list.Contains(k)) list.Add(k); }
        if (problem.HasFlag(RepoProblem.Locked)) Add(RepoRepairKind.RemoveLocks, RepoRepairKind.Status);
        if (problem.HasFlag(RepoProblem.TimedOut) || problem.HasFlag(RepoProblem.Syncing)) Add(RepoRepairKind.PullLong, RepoRepairKind.Status, RepoRepairKind.Fetch);
        if (problem.HasFlag(RepoProblem.WrongBranch) || problem.HasFlag(RepoProblem.NoUpstream)) Add(RepoRepairKind.CheckoutDefault, RepoRepairKind.Status, RepoRepairKind.Fetch);
        if (problem.HasFlag(RepoProblem.Diverged)) Add(RepoRepairKind.Status, RepoRepairKind.Fetch, RepoRepairKind.ResetToOrigin);
        if (problem.HasFlag(RepoProblem.Offline)) Add(RepoRepairKind.Fetch, RepoRepairKind.Status);
        if (problem.HasFlag(RepoProblem.Other)) Add(RepoRepairKind.Status, RepoRepairKind.Fetch, RepoRepairKind.PullLong);
        return list;
    }

    /// <summary>"main" from <c>origin/main</c> (the output of <c>git symbolic-ref --short refs/remotes/origin/HEAD</c>); empty when unreadable.</summary>
    public static string BranchFromOriginHead(string output)
    {
        var line = output.Replace("\r", "").Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? string.Empty;
        return line.StartsWith("origin/", StringComparison.Ordinal) ? line["origin/".Length..] : string.Empty;
    }

    /// <summary>Name of the branch that keeps local commits before a reset, e.g. <c>devpilot-backup-20261229-0958</c>.</summary>
    public static string BackupBranchName(DateTime now) => "devpilot-backup-" + now.ToString("yyyyMMdd-HHmm", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Runs one repair in <paramref name="path"/>. The result is shown like any repository command (status line,
    /// last lines, full output). A timeout is reported as such, never as an exit code.
    /// </summary>
    public static async Task<RepoCommandResult> RunAsync(IGitRunner git, string path, RepoRepairKind kind, DateTime now, CancellationToken ct = default, Func<bool>? gitRunning = null)
    {
        var name = Label(kind);
        var steps = new List<(string Command, GitRun Run)>();
        RepoCommandResult Finish(RepoCommandStatus status, int exit, string last)
        {
            var transcript = string.Join("\n\n", steps.Select(s => RepoOutput.Step(s.Command, s.Run.StdOut, s.Run.StdErr)));
            var body = last.Length > 0 ? (transcript.Length > 0 ? transcript + "\n" : string.Empty) + last : transcript;
            return new RepoCommandResult(path, name, status, exit, RepoCommandRunner.Tail(body), now, ShowAllLines: true) { FullOutput = transcript.Length > 0 ? transcript + (last.Length > 0 ? "\n\n" + last : string.Empty) : last };
        }

        // Runs a step; returns a final result when it did not work, else null.
        async Task<RepoCommandResult?> Step(IReadOnlyList<string> args, TimeSpan timeout)
        {
            var run = await git.RunAsync(path, args, timeout, ct).ConfigureAwait(false);
            steps.Add(("git " + string.Join(' ', args), run));
            if (run.GitMissing) return Finish(RepoCommandStatus.StartFailed, -1, "git was not found. Install Git for Windows and restart DevPilot.");
            if (run.TimedOut) return Finish(RepoCommandStatus.TimedOut, -1, $"git did not finish within {Math.Max(1, (int)timeout.TotalMinutes)} min and was stopped.");
            if (run.ExitCode != 0) return Finish(RepoCommandStatus.Failed, run.ExitCode, string.Empty);
            return null;
        }

        async Task<string> DefaultBranchAsync()
        {
            var head = await git.RunAsync(path, ["symbolic-ref", "--short", "refs/remotes/origin/HEAD"], QuickTimeout, ct).ConfigureAwait(false);
            if (!head.TimedOut && !head.GitMissing && head.ExitCode == 0 && BranchFromOriginHead(head.StdOut) is { Length: > 0 } b) return b;
            foreach (var candidate in new[] { "main", "master" })
            {
                var has = await git.RunAsync(path, ["rev-parse", "--verify", "--quiet", "refs/remotes/origin/" + candidate], QuickTimeout, ct).ConfigureAwait(false);
                if (!has.TimedOut && !has.GitMissing && has.ExitCode == 0) return candidate;
            }
            return "main";
        }

        switch (kind)
        {
            case RepoRepairKind.Status:
                if (await Step(["status", "-sb"], QuickTimeout).ConfigureAwait(false) is { } s1) return s1;
                if (await Step(["log", "--oneline", "--decorate", "-n", "3"], QuickTimeout).ConfigureAwait(false) is { } s2) return s2;
                return Finish(RepoCommandStatus.Succeeded, 0, string.Empty);

            case RepoRepairKind.Fetch:
                if (await Step(["fetch", "origin"], LongTimeout).ConfigureAwait(false) is { } f) return f;
                return Finish(RepoCommandStatus.Succeeded, 0, steps[0].Run.StdOut.Length + steps[0].Run.StdErr.Length == 0 ? "Nothing new on the remote." : string.Empty);

            case RepoRepairKind.PullLong:
                if (await Step(["pull", "--ff-only"], LongTimeout).ConfigureAwait(false) is { } p)
                {
                    // A failed pull is classified like any pull, so the status line says why.
                    if (p.Status == RepoCommandStatus.Failed)
                    {
                        var run = steps[^1].Run;
                        var status = RepoPull.Classify(run.ExitCode, run.StdOut, run.StdErr);
                        return Finish(RepoCommandStatus.Failed, run.ExitCode, "→ " + RepoPull.Describe(status, run.StdOut, run.StdErr));
                    }
                    return p;
                }
                return Finish(RepoCommandStatus.Succeeded, 0, string.Empty);

            case RepoRepairKind.RemoveLocks:
            {
                var (ok, skipped, lines) = RepoLocks.Remove(path, gitRunning, now);
                var text = string.Join("\n", lines);
                return Finish(ok ? RepoCommandStatus.Succeeded : skipped ? RepoCommandStatus.Skipped : RepoCommandStatus.Failed, ok || skipped ? 0 : -1, text);
            }

            case RepoRepairKind.CheckoutDefault:
            {
                var branch = await DefaultBranchAsync().ConfigureAwait(false);
                if (await Step(["checkout", branch], QuickTimeout).ConfigureAwait(false) is { } c) return c;
                return Finish(RepoCommandStatus.Succeeded, 0, $"Now on {branch}.");
            }

            case RepoRepairKind.ResetToOrigin:
            {
                if (await Step(["fetch", "origin"], LongTimeout).ConfigureAwait(false) is { } rf) return rf;
                // The branch it follows; without one, the main branch of the remote.
                var up = await git.RunAsync(path, ["rev-parse", "--abbrev-ref", "--symbolic-full-name", "@{u}"], QuickTimeout, ct).ConfigureAwait(false);
                var target = !up.TimedOut && !up.GitMissing && up.ExitCode == 0 && up.StdOut.Trim() is { Length: > 0 } u ? u : "origin/" + await DefaultBranchAsync().ConfigureAwait(false);
                var backup = BackupBranchName(now);
                // Local commits stay reachable on the backup branch; uncommitted changes cannot be kept.
                if (await Step(["branch", backup], QuickTimeout).ConfigureAwait(false) is { } rb) return rb;
                if (await Step(["reset", "--hard", target], QuickTimeout).ConfigureAwait(false) is { } rr) return rr;
                return Finish(RepoCommandStatus.Succeeded, 0, $"Now equal to {target}. Earlier commits: branch {backup}.");
            }
        }
        return Finish(RepoCommandStatus.Skipped, 0, "Nothing to do.");
    }
}
