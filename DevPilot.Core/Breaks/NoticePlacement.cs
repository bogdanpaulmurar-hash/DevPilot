using DevPilot.Models;

namespace DevPilot.Core.Breaks;

/// <summary>Where a small card goes inside a work area (pure maths, so it can be tested without WPF).</summary>
public static class NoticePlacement
{
    public static (double Left, double Top) Place(NoticeCorner corner, double areaLeft, double areaTop, double areaRight, double areaBottom,
        double width, double height, double margin)
    {
        bool right = corner is NoticeCorner.TopRight or NoticeCorner.BottomRight;
        bool bottom = corner is NoticeCorner.BottomLeft or NoticeCorner.BottomRight;
        double left = right ? areaRight - width - margin : areaLeft + margin;
        double top = bottom ? areaBottom - height - margin : areaTop + margin;
        return (Math.Max(areaLeft, left), Math.Max(areaTop, top));
    }
}
