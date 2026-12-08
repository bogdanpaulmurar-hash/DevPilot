using System.Text.RegularExpressions;

namespace DevPilot.Core.Repos;

/// <summary>Result of a sync check: <see cref="Busy"/> with the reason, and when the folder became busy last.</summary>
public sealed record SyncCheck(bool Busy, string Reason, DateTime? LastChangeUtc = null)
{
    public static readonly SyncCheck Quiet = new(false, string.Empty);
}

/// <summary>
/// Tells whether a clone on a synced drive (Google Drive, OneDrive) looks like the drive is still writing it. There is
/// no API for "sync finished", so it reads the files only: the drive's temporary folders, conflict copies inside
/// <c>.git</c>, and how recently files in <c>.git</c> were written or created. A pull while the drive still writes
/// <c>.git</c> can damage the clone.
/// </summary>
public static partial class SyncedDrive
{
    public const int MinQuietSeconds = 0;
    public const int MaxQuietSeconds = 1800;
    public static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(3);
    public static readonly TimeSpan PollEvery = TimeSpan.FromSeconds(15);

    /// <summary>Folders Google Drive for desktop fills while it downloads or uploads.</summary>
    private static readonly string[] TempFolders = [".tmp.drivedownload", ".tmp.driveupload"];

    /// <summary>Files and folders in <c>.git</c> whose change means the history moved. <c>index</c> and <c>FETCH_HEAD</c> are left out: a plain <c>git status</c> or fetch rewrites them.</summary>
    private static readonly string[] Watched = ["HEAD", "ORIG_HEAD", "packed-refs", "refs", @"logs\HEAD", @"objects\pack"];

    private const int MaxFiles = 2000;

    /// <summary>"index (1)", "HEAD (2)", "main (1)": the copy a synced drive makes when both sides changed a file.</summary>
    [GeneratedRegex(@" \(\d+\)(\.[^.\\]+)?$")]
    private static partial Regex ConflictName();

    /// <summary>The path is on a synced drive: a Google Drive folder ("My Drive", "Shared drives", a drive labelled Google Drive) or under OneDrive.</summary>
    public static bool IsSynced(string path, IEnumerable<string>? oneDriveRoots = null, Func<string, string?>? volumeLabel = null)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        var p = path.Replace('/', '\\').TrimEnd('\\') + "\\";
        if (p.Contains(@"\My Drive\", StringComparison.OrdinalIgnoreCase) || p.Contains(@"\Shared drives\", StringComparison.OrdinalIgnoreCase))
            return true;
        foreach (var root in oneDriveRoots ?? OneDriveRoots())
        {
            if (string.IsNullOrWhiteSpace(root)) continue;
            var r = root.Replace('/', '\\').TrimEnd('\\') + "\\";
            if (p.StartsWith(r, StringComparison.OrdinalIgnoreCase)) return true;
        }
        var label = (volumeLabel ?? VolumeLabel)(p);
        return label is not null && label.Contains("Google Drive", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks <paramref name="repo"/>: busy when a drive temp folder above it has files, when <c>.git</c> holds a
    /// conflict copy, or when a watched file in <c>.git</c> was written or created less than <paramref name="quiet"/>
    /// ago and after <paramref name="ownUntilUtc"/> (the end of DevPilot's own last git action on it).
    /// </summary>
    public static SyncCheck Check(string repo, TimeSpan quiet, DateTime nowUtc, DateTime? ownUntilUtc = null)
    {
        try
        {
            var dir = new DirectoryInfo(repo);
            for (var d = dir; d is not null; d = d.Parent)
                foreach (var name in TempFolders)
                {
                    var t = Path.Combine(d.FullName, name);
                    if (Directory.Exists(t) && Directory.EnumerateFileSystemEntries(t).Any())
                        return new SyncCheck(true, $"the drive is still transferring files ({t})", nowUtc);
                }

            var git = Path.Combine(repo, ".git");
            if (!Directory.Exists(git)) return SyncCheck.Quiet;   // a worktree file or no clone: nothing to judge

            var conflict = Files(git, Directory.EnumerateFiles(git).Concat(Under(Path.Combine(git, "refs"))))
                .FirstOrDefault(f => ConflictName().IsMatch(Path.GetFileName(f)));
            if (conflict is not null)
                return new SyncCheck(true, $"the drive made a conflict copy: {Path.GetRelativePath(repo, conflict)}. Check the clone, then delete the copy");

            if (quiet <= TimeSpan.Zero) return SyncCheck.Quiet;
            DateTime newest = DateTime.MinValue;
            string newestFile = string.Empty;
            foreach (var f in Files(git, Watched.SelectMany(w => Expand(Path.Combine(git, w)))))
            {
                var info = new FileInfo(f);
                var t = info.LastWriteTimeUtc > info.CreationTimeUtc ? info.LastWriteTimeUtc : info.CreationTimeUtc;
                if (t > newest) { newest = t; newestFile = f; }
            }
            if (newest == DateTime.MinValue) return SyncCheck.Quiet;
            if (ownUntilUtc is { } own && newest <= own.AddSeconds(5)) return SyncCheck.Quiet;   // DevPilot wrote it
            if (nowUtc - newest < quiet)
                return new SyncCheck(true, $"files in .git changed {Ago(nowUtc - newest)} ago ({Path.GetRelativePath(repo, newestFile)})", newest);
            return SyncCheck.Quiet;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new SyncCheck(true, "the clone could not be read: " + ex.Message, nowUtc);
        }
    }

    /// <summary>How long to wait before checking again: until the quiet time has passed, at least a few seconds, at most <see cref="PollEvery"/>.</summary>
    public static TimeSpan NextWait(SyncCheck check, TimeSpan quiet, DateTime nowUtc)
    {
        if (check.LastChangeUtc is not { } last) return PollEvery;
        var left = last + quiet - nowUtc + TimeSpan.FromSeconds(1);
        if (left < TimeSpan.FromSeconds(3)) left = TimeSpan.FromSeconds(3);
        return left > PollEvery ? PollEvery : left;
    }

    private static string Ago(TimeSpan t) => t.TotalSeconds < 90 ? $"{Math.Max(0, (int)t.TotalSeconds)} s" : $"{(int)t.TotalMinutes} min";

    private static IEnumerable<string> Expand(string path) =>
        File.Exists(path) ? [path] : Under(path);

    private static IEnumerable<string> Under(string folder) =>
        Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories) : [];

    private static IEnumerable<string> Files(string git, IEnumerable<string> files) => files.Take(MaxFiles);

    private static IEnumerable<string> OneDriveRoots() =>
        new[] { "OneDrive", "OneDriveCommercial", "OneDriveConsumer" }
            .Select(Environment.GetEnvironmentVariable)
            .Where(v => !string.IsNullOrWhiteSpace(v))!;

    private static string? VolumeLabel(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path);
            return string.IsNullOrEmpty(root) || root.StartsWith(@"\\", StringComparison.Ordinal) ? null : new DriveInfo(root).VolumeLabel;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }
}
