namespace DevPilot.Core.Repos;

/// <summary>Builds the install command of a repository from a script the user picked, so no command has to be typed.</summary>
public static class InstallCommandBuilder
{
    /// <summary>
    /// The command (run by cmd.exe in the repository folder) that runs <paramref name="file"/> from its own folder.
    /// Paths inside the repository stay relative; <c>.ps1</c> and <c>.py</c> files get their interpreter.
    /// </summary>
    public static string FromFile(string repo, string file)
    {
        var full = Path.GetFullPath(file);
        var root = Path.GetFullPath(repo).TrimEnd('\\', '/');
        var dir = Path.GetDirectoryName(full) ?? root;
        var name = Path.GetFileName(full);

        string Rel(string p)
        {
            var r = Path.GetRelativePath(root, p);
            return r.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(r) ? p : r;
        }

        var run = Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".ps1" => $"powershell -NoProfile -ExecutionPolicy Bypass -File \"{name}\"",
            ".py" => $"python \"{name}\"",
            _ => $"call \"{name}\"",
        };
        var rel = Rel(dir);
        return rel == "." ? run : $"cd /d \"{rel}\" && {run}";
    }
}
