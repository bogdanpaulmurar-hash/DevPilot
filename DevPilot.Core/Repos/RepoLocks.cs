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
            var refs = Path.Combine(git, "refs");
            if (Directory.Exists(refs)) found.AddRange(Directory.EnumerateFiles(refs, "*.lock", SearchOption.AllDirectories).Take(MaxFiles));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return found.Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxFiles).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>The path as shown to the user: relative to the clone.</summary>
    public static string Shown(string repo, string file) => Path.GetRelativePath(repo, file);

    /// <summary>
    /// Deletes the lock files. <paramref name="gitRunning"/>: true when a git process is running anywhere; then nothing is
    /// deleted, because a running git may own the lock. Returns the lines for the output and whether everything worked.
    /// </summary>
    public static (bool Ok, bool Skipped, IReadOnlyList<string> Lines) Remove(string repo, Func<bool>? gitRunning)
    {
        var locks = Find(repo);
        if (locks.Count == 0) return (true, false, ["No lock files found in .git.", "If git still cannot write, the drive may be syncing: pause it and try again."]);
        if (gitRunning?.Invoke() == true)
            return (false, true, ["A git process is running, so a lock may be in use. Nothing was deleted.", "Close terminals, editors and other tools that use git, then try again."]);
        var lines = new List<string>();
        bool ok = true;
        foreach (var file in locks)
        {
            try
            {
                var written = File.GetLastWriteTime(file);
                File.Delete(file);
                lines.Add($"Removed {Shown(repo, file)} (written {written:g})");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ok = false;
                lines.Add($"Could not remove {Shown(repo, file)}: {ex.Message}");
            }
        }
        return (ok, false, lines);
    }
}
