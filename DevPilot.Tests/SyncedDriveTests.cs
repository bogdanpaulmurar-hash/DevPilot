using DevPilot.Core.Config;
using DevPilot.Core.Repos;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

/// <summary>Waiting for a synced drive (Google Drive, OneDrive) to finish writing a clone before it is pulled.</summary>
public sealed class SyncedDriveTests : IDisposable
{
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(120);
    private readonly string _root = Path.Combine(Path.GetTempPath(), "devpilot-sync-" + Guid.NewGuid().ToString("N"));

    public SyncedDriveTests() => Directory.CreateDirectory(_root);
    public void Dispose() { try { Directory.Delete(_root, true); } catch (IOException) { } }

    /// <summary>A clone whose watched .git files were all written <paramref name="age"/> ago.</summary>
    private string Clone(TimeSpan age, string name = "repo")
    {
        var repo = Path.Combine(_root, name);
        foreach (var f in new[] { @".git\HEAD", @".git\refs\heads\main", @".git\index" })
        {
            var p = Path.Combine(repo, f);
            Directory.CreateDirectory(Path.GetDirectoryName(p)!);
            File.WriteAllText(p, "x");
            Touch(p, DateTime.UtcNow - age);
        }
        return repo;
    }

    private static void Touch(string file, DateTime utc)
    {
        File.SetCreationTimeUtc(file, utc);
        File.SetLastWriteTimeUtc(file, utc);
    }

    [Fact]
    public void A_clone_untouched_for_longer_than_the_quiet_time_is_quiet()
    {
        var repo = Clone(TimeSpan.FromMinutes(10));
        Assert.False(SyncedDrive.Check(repo, Quiet, DateTime.UtcNow).Busy);
    }

    [Fact]
    public void A_ref_written_moments_ago_means_the_drive_is_still_writing()
    {
        var repo = Clone(TimeSpan.FromMinutes(10));
        Touch(Path.Combine(repo, @".git\refs\heads\main"), DateTime.UtcNow.AddSeconds(-20));
        var check = SyncedDrive.Check(repo, Quiet, DateTime.UtcNow);
        Assert.True(check.Busy);
        Assert.Contains(@"refs\heads\main", check.Reason);
        Assert.NotNull(check.LastChangeUtc);
    }

    [Fact]
    public void The_index_is_ignored_because_git_status_rewrites_it()
    {
        var repo = Clone(TimeSpan.FromMinutes(10));
        Touch(Path.Combine(repo, @".git\index"), DateTime.UtcNow);
        Assert.False(SyncedDrive.Check(repo, Quiet, DateTime.UtcNow).Busy);
    }

    [Fact]
    public void Changes_made_by_DevPilot_itself_do_not_count()
    {
        var repo = Clone(TimeSpan.FromMinutes(10));
        var written = DateTime.UtcNow.AddSeconds(-30);
        Touch(Path.Combine(repo, @".git\HEAD"), written);
        Assert.True(SyncedDrive.Check(repo, Quiet, DateTime.UtcNow).Busy);
        Assert.False(SyncedDrive.Check(repo, Quiet, DateTime.UtcNow, ownUntilUtc: written).Busy);
    }

    [Fact]
    public void A_newly_downloaded_file_counts_by_its_creation_time_even_with_an_old_write_time()
    {
        var repo = Clone(TimeSpan.FromMinutes(10));
        var pack = Path.Combine(repo, @".git\objects\pack\pack-1.pack");
        Directory.CreateDirectory(Path.GetDirectoryName(pack)!);
        File.WriteAllText(pack, "x");
        File.SetLastWriteTimeUtc(pack, DateTime.UtcNow.AddHours(-3));   // the drive keeps the original write time
        File.SetCreationTimeUtc(pack, DateTime.UtcNow.AddSeconds(-5));
        Assert.True(SyncedDrive.Check(repo, Quiet, DateTime.UtcNow).Busy);
    }

    [Fact]
    public void Files_in_a_drive_temp_folder_above_the_clone_mean_busy()
    {
        var repo = Clone(TimeSpan.FromMinutes(10), @"Dev\repo");
        var temp = Path.Combine(_root, ".tmp.drivedownload");
        Directory.CreateDirectory(temp);
        Assert.False(SyncedDrive.Check(repo, Quiet, DateTime.UtcNow).Busy);   // an empty temp folder is normal
        File.WriteAllText(Path.Combine(temp, "123"), "x");
        var check = SyncedDrive.Check(repo, Quiet, DateTime.UtcNow);
        Assert.True(check.Busy);
        Assert.Contains("transferring", check.Reason);
    }

    [Theory]
    [InlineData(@".git\index (1)")]
    [InlineData(@".git\HEAD (2)")]
    [InlineData(@".git\refs\heads\main (1)")]
    public void A_conflict_copy_in_git_means_busy(string file)
    {
        var repo = Clone(TimeSpan.FromMinutes(10));
        var p = Path.Combine(repo, file);
        File.WriteAllText(p, "x");
        Touch(p, DateTime.UtcNow.AddHours(-1));
        var check = SyncedDrive.Check(repo, Quiet, DateTime.UtcNow);
        Assert.True(check.Busy);
        Assert.Contains("conflict copy", check.Reason);
    }

    [Fact]
    public void A_quiet_time_of_zero_checks_only_temp_folders_and_conflict_copies()
    {
        var repo = Clone(TimeSpan.Zero);
        Assert.False(SyncedDrive.Check(repo, TimeSpan.Zero, DateTime.UtcNow).Busy);
    }

    [Theory]
    [InlineData(@"G:\My Drive\Dev\ZonePilot", true)]
    [InlineData(@"G:\Shared drives\Team\Repo", true)]
    [InlineData(@"C:\Users\me\OneDrive - Example\Repo", true)]
    [InlineData(@"D:\AppsBogdan\ZonePilot", false)]
    [InlineData(@"C:\Dev\Repo", false)]
    public void Synced_drives_are_recognised_by_path(string path, bool synced) =>
        Assert.Equal(synced, SyncedDrive.IsSynced(path, [@"C:\Users\me\OneDrive - Example"], _ => "Local Disk"));

    [Fact]
    public void A_drive_labelled_Google_Drive_is_synced_whatever_the_folder_names() =>
        Assert.True(SyncedDrive.IsSynced(@"H:\Projects\Repo", [], _ => "Google Drive"));

    [Fact]
    public void The_next_check_comes_when_the_quiet_time_has_passed_but_not_later_than_the_poll_interval()
    {
        var now = DateTime.UtcNow;
        var soon = SyncedDrive.NextWait(new SyncCheck(true, "x", now - Quiet + TimeSpan.FromSeconds(5)), Quiet, now);
        Assert.InRange(soon, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(7));
        Assert.Equal(SyncedDrive.PollEvery, SyncedDrive.NextWait(new SyncCheck(true, "x", now), Quiet, now));
        Assert.Equal(SyncedDrive.PollEvery, SyncedDrive.NextWait(new SyncCheck(true, "x"), Quiet, now));
    }

    [Fact]
    public void Syncing_is_a_skip_not_a_failure()
    {
        var r = new RepoPullResult("x", RepoPullStatus.Syncing, "m", DateTime.Now);
        Assert.True(r.IsSkipped);
        Assert.Equal("Skipped: drive still syncing", r.StatusText);
    }

    [Fact]
    public void The_setting_is_on_by_default_and_the_quiet_time_is_clamped()
    {
        var s = new AppSettings();
        Assert.True(s.Repos.WaitForSync);
        Assert.Equal(120, s.Repos.SyncQuietSeconds);
        s.Repos.SyncQuietSeconds = 99999;
        Normalizer.Normalize(s);
        Assert.Equal(SyncedDrive.MaxQuietSeconds, s.Repos.SyncQuietSeconds);
    }
}
