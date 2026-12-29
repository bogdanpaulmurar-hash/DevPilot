namespace DevPilot.Core.Repos;

/// <summary>
/// Lock files git leaves behind when it is stopped in the middle of a command (or when a synced drive holds a file):
/// <c>.git\index.lock</c>, <c>.git\HEAD.lock</c>, <c>.git\refs\…\*.lock</c>. While one exists git refuses to write
/// ("Unable to create '….lock': File exists").
/// </summary>
public static class RepoLocks
{
    private const int MaxFiles = 50;

    /// <summary>The lock files of the clone at <paramref name="repo"/>. Only the top of <c>.git</c> and <c>refs</c> are looked at (the object store is huge on a synced drive).</summary>
    public static IReadOnlyList<string> Find(string repo)
    {
        var git = Path.Combine(repo, ".git");
        var found = new List<string>();
        if (!Directory.Exists(git)) return found;   // a worktree or submodule has a .git file: not handled
        try
        {
            found.AddRange(Directory.EnumerateFiles(git, "*.lock", SearchOption.TopDirectoryOnly));
            // A synced drive can hide a file from the listing: look for the usual ones by name as well.
            foreach (var name in new[] { "index.lock", "HEAD.lock", "config.lock", "shallow.lock", "packed-refs.lock", "ORIG_HEAD.lock", "FETCH_HEAD.lock", "MERGE_HEAD.lock" })
                if (File.Exists(Path.Combine(git, name))) found.Add(Path.Combine(git, name));
            var refs = Path.Combine(git, "refs");
            if (Directory.Exists(refs)) found.AddRange(Directory.EnumerateFiles(refs, "*.lock", SearchOption.AllDirectories).Take(MaxFiles));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return found.Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxFiles).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>The path as shown to the user: relative to the clone.</summary>
    public static string Shown(string repo, string file) => Path.GetRelativePath(repo, file);

    /// <summary>A lock older than this is stale: a running git holds a lock for seconds, so another git process on the PC does not make it live.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Deletes the lock files. <paramref name="gitRunning"/>: true when a git process runs anywhere on the PC; then only
    /// locks older than <see cref="StaleAfter"/> are deleted, younger ones may be in use. A read-only lock is made writable first.
    /// Returns the lines for the output, whether nothing went wrong and whether some lock was left because it may be in use.
    /// </summary>
    public static (bool Ok, bool Skipped, IReadOnlyList<string> Lines) Remove(string repo, Func<bool>? gitRunning, DateTime? now = null)
    {
        var locks = Find(repo);
        if (locks.Count == 0) return (true, false, ["No lock files found in .git.", "If git still cannot write, the drive may be syncing: pause it and try again."]);
        var at = now ?? DateTime.Now;
        bool running = gitRunning?.Invoke() == true;
        var lines = new List<string>();
        bool ok = true, left = false;
        foreach (var file in locks)
        {
            try
            {
                var written = File.GetLastWriteTime(file);
                if (running && at - written < StaleAfter)
                {
                    left = true;
                    lines.Add($"Left {Shown(repo, file)} (written {written:T}): a git process is running and the lock is recent, so it may be in use. Close terminals and editors that use git, wait two minutes and try again.");
                    continue;
                }
                File.SetAttributes(file, FileAttributes.Normal);
                File.Delete(file);
                lines.Add($"Removed {Shown(repo, file)} (written {written:g})");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ok = false;
                lines.Add($"Could not remove {Shown(repo, file)}: {ex.Message}");
            }
        }
        return (ok, left, lines);
    }
}
