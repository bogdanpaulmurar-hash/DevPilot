using DevPilot.Core.Repos;
using Xunit;

namespace DevPilot.Tests;

public class RepoBranchCheckTests
{
    [Theory]
    [InlineData("main", "main", null)]
    [InlineData("main", "feature/x", "feature/x")]
    [InlineData("main", "detached", "detached")]
    [InlineData("", "feature/x", null)]
    [InlineData("main", "", null)]
    public void Differing_reports_only_a_known_other_branch(string cloud, string local, string? expected) =>
        Assert.Equal(expected, RepoBranchCheck.Differing(cloud, local));
}
