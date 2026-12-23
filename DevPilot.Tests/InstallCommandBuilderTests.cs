using DevPilot.Core.Repos;
using Xunit;

namespace DevPilot.Tests;

public class InstallCommandBuilderTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "dp-icb-repo");

    [Fact]
    public void Script_in_the_repository_folder_is_called_by_name() =>
        Assert.Equal("call \"install.cmd\"", InstallCommandBuilder.FromFile(Root, Path.Combine(Root, "install.cmd")));

    [Fact]
    public void Script_in_a_subfolder_runs_from_that_folder()
    {
        var cmd = InstallCommandBuilder.FromFile(Root, Path.Combine(Root, "tools", "setup", "go.bat"));
        Assert.Equal("cd /d \"" + Path.Combine("tools", "setup") + "\" && call \"go.bat\"", cmd);
    }

    [Fact]
    public void Powershell_and_python_scripts_get_their_interpreter()
    {
        Assert.Contains("-ExecutionPolicy Bypass -File \"i.ps1\"", InstallCommandBuilder.FromFile(Root, Path.Combine(Root, "i.ps1")));
        Assert.Equal("python \"i.py\"", InstallCommandBuilder.FromFile(Root, Path.Combine(Root, "i.py")));
    }

    [Fact]
    public void Script_outside_the_repository_keeps_its_full_folder()
    {
        var other = Path.Combine(Path.GetTempPath(), "dp-icb-other");
        var cmd = InstallCommandBuilder.FromFile(Root, Path.Combine(other, "x.cmd"));
        Assert.StartsWith("cd /d \"" + other + "\" && ", cmd);
    }
}
