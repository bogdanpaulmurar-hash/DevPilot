using DevPilot.Core.Rehab;
using Xunit;

namespace DevPilot.Tests;

public class BodyFigureTests
{
    [Fact]
    public void Every_pain_zone_has_a_spot_and_the_centre_of_a_spot_hits_itself()
    {
        Assert.Equal(RehabBody.PainZones.Select(z => z.Id).OrderBy(i => i), BodyFigure.Spots.Select(s => s.Id).OrderBy(i => i));
        foreach (var s in BodyFigure.Spots)
            Assert.Equal(s.Id, BodyFigure.HitTest(s.Cx, BodyFigure.PictureY(s.Cy)));
    }

    [Fact]
    public void A_point_far_from_every_zone_hits_nothing_and_the_outline_is_closed_and_symmetric()
    {
        Assert.Null(BodyFigure.HitTest(0.02, 0.02));
        var o = BodyFigure.Outline();
        Assert.Equal(BodyFigure.Outer.Count * 2 + BodyFigure.Inner.Count * 2, o.Count);
        Assert.Equal(1 - o[0].X, o[^1].X, 6);
    }
}
