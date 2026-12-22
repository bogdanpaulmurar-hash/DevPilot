using DevPilot.Core.Breaks;
using DevPilot.Models;
using Xunit;

namespace DevPilot.Tests;

public class NoticePlacementTests
{
    [Theory]
    [InlineData(NoticeCorner.TopLeft, 12, 12)]
    [InlineData(NoticeCorner.TopRight, 1568, 12)]
    [InlineData(NoticeCorner.BottomLeft, 12, 788)]
    [InlineData(NoticeCorner.BottomRight, 1568, 788)]
    public void Card_sits_in_the_chosen_corner(NoticeCorner corner, double left, double top)
    {
        var (l, t) = NoticePlacement.Place(corner, 0, 0, 1920, 1000, 340, 200, 12);
        Assert.Equal((left, top), (l, t));
    }

    [Fact]
    public void Card_never_leaves_the_area_on_the_left_or_top()
    {
        var (l, t) = NoticePlacement.Place(NoticeCorner.BottomRight, 0, 0, 200, 100, 340, 200, 12);
        Assert.Equal((0, 0), (l, t));
    }

    [Fact]
    public void Default_is_top_left()
    {
        Assert.Equal(NoticeCorner.TopLeft, new BreakSettings().NoticeCorner);
    }
}
