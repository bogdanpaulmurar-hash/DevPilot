using DevPilot.Core.Interfaces;
using DevPilot.Core.Repos;
using DevPilot.Infrastructure.Services;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

/// <summary>The Repair menu: which actions fit which problem, what they run, and how a timeout is reported.</summary>
public sealed class RepoRepairTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "devpilot-repair-" + Guid.NewGuid().ToString("N"));

    public RepoRepairTests() => Directory.CreateDirectory(_root);
    public void Dispose() { try { Directory.Delete(_root, true); } catch (IOException) { } }

    private string Repo(string name, params string[] files)
    {
        var dir = Path.Combine(_root, name);
        Directory.CreateDirectory(Path.Combine(dir, ".git"));
        foreach (var f in files) File.WriteAllText(Path.Combine(dir, f), "");
        return dir;
    }

    private sealed class ScriptGit(Func<string, string[], GitRun> answer) : IGitRunner
    {
        public readonly List<string> Calls = [];
        public readonly List<TimeSpan> Timeouts = [];
        public Task<GitRun> RunAsync(string workingDirectory, IReadOnlyList<string> args, TimeSpan timeout, CancellationToken ct = default)
        {
            lock (Calls) { Calls.Add(string.Join(' ', args)); Timeouts.Add(timeout); }
            return Task.FromResult(answer(workingDirectory, [.. args]));
        }
    }

    private static GitRun Ok(string output = "") => new(0, output, "");

    // ── Which repairs fit ───────────────────────────────────────────────

    [Fact]
    public void A_timeout_suggests_the_long_retry_first()
    {
        var p = RepoRepairs.Detect("Update: Partial\nThe cloud copy was not pulled: Timed out: git did not finish in time and was stopped.", false);
        Assert.True(p.HasFlag(RepoProblem.TimedOut));
        Assert.Equal(RepoRepairKind.PullLong, RepoRepairs.Suggest(p)[0]);
    }

    [Fact]
    public void Diverged_branches_offer_status_and_fetch_before_the_reset()
    {
        var s = RepoRepairs.Suggest(RepoRepairs.Detect("Skipped: diverged", false));
        Assert.Equal(new[] { RepoRepairKind.Status, RepoRepairKind.Fetch, RepoRepairKind.ResetToOrigin }, s);
    }

    [Fact]
    public void A_copy_on_another_branch_suggests_switching_to_main()
    {
        var s = RepoRepairs.Suggest(RepoRepairs.Detect("Updated", wrongBranch: true));
        Assert.Equal(RepoRepairKind.CheckoutDefault, s[0]);
    }

    [Fact]
    public void Nothing_is_suggested_when_nothing_went_wrong()
    {
        Assert.Empty(RepoRepairs.Suggest(RepoRepairs.Detect("Up to date", false)));
    }

    [Fact]
    public void The_branch_is_read_from_origin_HEAD()
    {
        Assert.Equal("main", RepoRepairs.BranchFromOriginHead("origin/main\n"));
        Assert.Equal(string.Empty, RepoRepairs.BranchFromOriginHead("fatal: not a symbolic ref"));
    }

    // ── Running them ────────────────────────────────────────────────────

    [Fact]
    public async Task Status_shows_the_branch_line_and_the_last_commits()
    {
        var repo = Repo("s");
        var git = new ScriptGit((_, a) => a[0] == "status" ? Ok("## main...origin/main [behind 2]\n") : Ok("abc123 (HEAD -> main) Fix\n"));
        var r = await RepoRepairs.RunAsync(git, repo, RepoRepairKind.Status, DateTime.Now);
        Assert.Equal(RepoCommandStatus.Succeeded, r.Status);
        Assert.Contains("behind 2", r.FullOutput);
        Assert.Contains("abc123", r.FullOutput);
        Assert.Equal(new[] { "status -sb", "log --oneline --decorate -n 3" }, git.Calls);
    }

    [Fact]
    public async Task The_long_pull_uses_the_long_timeout_and_a_timeout_is_not_an_exit_code()
    {
        var repo = Repo("t");
        var git = new ScriptGit((_, _) => new GitRun(-1, "", "", TimedOut: true));
        var r = await RepoRepairs.RunAsync(git, repo, RepoRepairKind.PullLong, DateTime.Now);
        Assert.Equal(RepoCommandStatus.TimedOut, r.Status);
        Assert.Equal("Timed out", r.StatusText);
        Assert.Equal(RepoRepairs.LongTimeout, git.Timeouts[0]);
        Assert.Contains("30 min", r.OutputTail);
    }

    [Fact]
    public async Task A_failed_long_pull_says_why()
    {
        var repo = Repo("f");
        var git = new ScriptGit((_, _) => new GitRun(1, "", "fatal: Not possible to fast-forward, aborting."));
        var r = await RepoRepairs.RunAsync(git, repo, RepoRepairKind.PullLong, DateTime.Now);
        Assert.Equal(RepoCommandStatus.Failed, r.Status);
        Assert.Contains("fast-forward is not possible", r.OutputTail);
    }

    [Fact]
    public async Task Checkout_goes_to_the_main_branch_of_the_remote()
    {
        var repo = Repo("c");
        var git = new ScriptGit((_, a) => a[0] == "symbolic-ref" ? Ok("origin/master\n") : Ok());
        var r = await RepoRepairs.RunAsync(git, repo, RepoRepairKind.CheckoutDefault, DateTime.Now);
        Assert.Equal(RepoCommandStatus.Succeeded, r.Status);
        Assert.Contains("checkout master", git.Calls);
    }

    [Fact]
    public async Task Reset_fetches_keeps_a_backup_branch_and_resets_to_the_upstream()
    {
        var repo = Repo("r");
        var git = new ScriptGit((_, a) => a[0] == "rev-parse" ? Ok("origin/main\n") : Ok());
        var now = new DateTime(2026, 12, 29, 9, 58, 0);
        var r = await RepoRepairs.RunAsync(git, repo, RepoRepairKind.ResetToOrigin, now);
        Assert.Equal(RepoCommandStatus.Succeeded, r.Status);
        Assert.Equal(new[] { "fetch origin", "rev-parse --abbrev-ref --symbolic-full-name @{u}", "branch devpilot-backup-20261229-0958", "reset --hard origin/main" }, git.Calls);
        Assert.Contains("devpilot-backup-20261229-0958", r.OutputTail);
    }

    [Fact]
    public async Task Reset_stops_when_the_fetch_fails_and_resets_nothing()
    {
        var repo = Repo("r2");
        var git = new ScriptGit((_, a) => a[0] == "fetch" ? new GitRun(128, "", "fatal: unable to access") : Ok());
        var r = await RepoRepairs.RunAsync(git, repo, RepoRepairKind.ResetToOrigin, DateTime.Now);
        Assert.Equal(RepoCommandStatus.Failed, r.Status);
        Assert.DoesNotContain(git.Calls, c => c.StartsWith("reset", StringComparison.Ordinal));
    }

    [Fact]
    public void Failed_with_exit_code_zero_is_no_longer_worded_as_an_exit_code()
    {
        var r = new RepoCommandResult("x", "Update", RepoCommandStatus.Failed, 0, "", DateTime.Now);
        Assert.Equal("Failed", r.StatusText);
        Assert.Equal("Partial", new RepoCommandResult("x", "Update", RepoCommandStatus.Partial, 0, "", DateTime.Now).StatusText);
    }

    // ── Timeout of synced drives and the Partial status ─────────────────

    [Fact]
    public void The_timeout_for_synced_drives_follows_the_setting_within_its_limits()
    {
        Assert.Equal(TimeSpan.FromMinutes(10), RepoPull.SyncedTimeout(new RepoSettings()));
        Assert.Equal(TimeSpan.FromMinutes(120), RepoPull.SyncedTimeout(new RepoSettings { SyncedTimeoutMinutes = 9999 }));
        Assert.Equal(TimeSpan.FromMinutes(1), RepoPull.SyncedTimeout(new RepoSettings { SyncedTimeoutMinutes = 0 }));
    }

    private sealed class FakeConfig(AppSettings s) : IConfigStore
    {
        public AppSettings Current { get; } = s;
        public string ConfigPath => string.Empty;
        public string DataFolder => string.Empty;
        public string? LoadWarning => null;
        public event EventHandler<ConfigArea>? Changed;
        public void Load() { }
        public void Save() { }
        public void Touch(ConfigArea area) => Changed?.Invoke(this, area);
        public void Export(string path) => throw new NotSupportedException();
        public void Import(string path) => throw new NotSupportedException();
        public void Reset() => throw new NotSupportedException();
        public void Replace(AppSettings settings) => throw new NotSupportedException();
    }

    private sealed class FakeCommands : ICommandRunner
    {
        public Task<CommandRun> RunAsync(RepoCommand command, string workingDirectory, TimeSpan timeout, CancellationToken ct = default) =>
            Task.FromResult(new CommandRun(0, "built ok\n"));
    }

    private sealed class FakeTools : IToolControl
    {
        public bool IsRunning(ToolEntry tool) => false;
        public Task StopAsync(ToolEntry tool) => Task.CompletedTask;
        public Task<LaunchResult> StartAsync(ToolEntry tool) => Task.FromResult(LaunchResult.Ok());
    }

    [Fact]
    public async Task Update_with_a_cloud_copy_that_times_out_is_partial_not_failed()
    {
        var cloud = Repo("cloud", "tool.py", "Install.bat");
        var local = Repo("local", "tool.py", "Install.bat");
        var settings = new AppSettings();
        settings.Repos.Items.Add(new RepoConfig { Path = cloud, LocalPath = local });
        var git = new ScriptGit((dir, a) =>
        {
            if (a[0] == "status") return Ok();
            bool isCloud = string.Equals(RepoScanner.Normalize(dir), RepoScanner.Normalize(cloud), StringComparison.OrdinalIgnoreCase);
            return isCloud ? new GitRun(-1, "", "", TimedOut: true) : Ok("Updating a..b\nFast-forward\n 1 file changed, 1 insertion(+)\n");
        });
        var svc = new RepoSyncService(new FakeConfig(settings), git, new FakeCommands(), new FakeTools());
        var r = await svc.UpdateAsync(cloud);
        Assert.Equal(RepoCommandStatus.Partial, r.Status);
        Assert.Equal("Partial", r.StatusText);
        Assert.Contains("The cloud copy was not pulled", r.OutputTail);
        Assert.Contains("Pulled the local copy", r.OutputTail);
    }

    [Fact]
    public async Task A_repair_through_the_service_is_kept_as_the_last_result_of_the_row()
    {
        var repo = Repo("kept");
        var git = new ScriptGit((_, _) => Ok("ok\n"));
        var svc = new RepoSyncService(new FakeConfig(new AppSettings()), git, new FakeCommands(), new FakeTools());
        var r = await svc.RepairAsync(repo, repo, RepoRepairKind.Fetch);
        Assert.Equal(RepoCommandStatus.Succeeded, r.Status);
        Assert.Same(r, svc.LastCommandResult(repo));
    }

    // ── Lock files ──────────────────────────────────────────────────────

    private static string Lock(string repo, string relative)
    {
        var f = Path.Combine(repo, ".git", relative);
        Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        File.WriteAllText(f, "");
        return f;
    }

    [Fact]
    public void A_lock_error_suggests_removing_the_locks_first()
    {
        var p = RepoRepairs.Detect("fatal: Unable to create 'G:/My Drive/Dev/AutoPilot/.git/index.lock': File exists.", false);
        Assert.True(p.HasFlag(RepoProblem.Locked));
        Assert.Equal(RepoRepairKind.RemoveLocks, RepoRepairs.Suggest(p)[0]);
        Assert.True(RepoRepairs.Detect("git could not set the changes aside: error: could not write index", false).HasFlag(RepoProblem.Locked));
    }

    [Fact]
    public void Locks_are_found_in_git_and_refs_but_not_elsewhere()
    {
        var repo = Repo("locks");
        var index = Lock(repo, "index.lock");
        var head = Lock(repo, @"refs\heads\main.lock");
        File.WriteAllText(Path.Combine(repo, "notes.lock"), "work file");
        var found = RepoLocks.Find(repo);
        Assert.Equal(2, found.Count);
        Assert.Contains(index, found);
        Assert.Contains(head, found);
    }

    [Fact]
    public async Task Remove_locks_deletes_them_when_no_git_runs()
    {
        var repo = Repo("rm");
        var index = Lock(repo, "index.lock");
        var r = await RepoRepairs.RunAsync(new ScriptGit((_, _) => Ok()), repo, RepoRepairKind.RemoveLocks, DateTime.Now, gitRunning: () => false);
        Assert.Equal(RepoCommandStatus.Succeeded, r.Status);
        Assert.False(File.Exists(index));
        Assert.Contains("index.lock", r.OutputTail);
    }

    [Fact]
    public async Task Remove_locks_refuses_while_git_runs_and_deletes_nothing()
    {
        var repo = Repo("busy");
        var index = Lock(repo, "index.lock");
        var r = await RepoRepairs.RunAsync(new ScriptGit((_, _) => Ok()), repo, RepoRepairKind.RemoveLocks, DateTime.Now, gitRunning: () => true);
        Assert.Equal(RepoCommandStatus.Skipped, r.Status);
        Assert.True(File.Exists(index));
    }

    [Fact]
    public async Task An_old_lock_is_removed_even_while_another_git_runs_and_a_read_only_one_too()
    {
        var repo = Repo("old");
        var index = Lock(repo, "index.lock");
        File.SetLastWriteTime(index, DateTime.Now.AddMinutes(-10));
        File.SetAttributes(index, FileAttributes.ReadOnly);
        var r = await RepoRepairs.RunAsync(new ScriptGit((_, _) => Ok()), repo, RepoRepairKind.RemoveLocks, DateTime.Now, gitRunning: () => true);
        Assert.Equal(RepoCommandStatus.Succeeded, r.Status);
        Assert.False(File.Exists(index));
    }

    [Fact]
    public async Task Remove_locks_with_nothing_to_remove_says_so()
    {
        var repo = Repo("none");
        var r = await RepoRepairs.RunAsync(new ScriptGit((_, _) => Ok()), repo, RepoRepairKind.RemoveLocks, DateTime.Now);
        Assert.Equal(RepoCommandStatus.Succeeded, r.Status);
        Assert.Contains("No lock files", r.OutputTail);
    }
}
