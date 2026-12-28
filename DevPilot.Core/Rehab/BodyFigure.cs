namespace DevPilot.Core.Rehab;

/// <summary>
/// The human silhouette (seen from behind) and the tap targets of the pain zones, in unit coordinates of the picture (0..1).
/// The geometry is the one of the phone app's body picture, so both look alike. Zone ids are those of <see cref="RehabBody.PainZones"/>.
/// </summary>
public static class BodyFigure
{
    /// <summary>A tap target: centre and radii, in zone space (see <see cref="PictureY"/> for the picture).</summary>
    public sealed record Spot(int Id, double Cx, double Cy, double Rx, double Ry);

    public static readonly IReadOnlyList<Spot> Spots =
    [
        new(1, 0.50, 0.08, 0.22, 0.05), new(2, 0.36, 0.21, 0.12, 0.06), new(3, 0.64, 0.21, 0.12, 0.06), new(4, 0.50, 0.30, 0.09, 0.045),
        new(5, 0.34, 0.385, 0.12, 0.05), new(6, 0.66, 0.385, 0.12, 0.05),
        new(7, 0.385, 0.52, 0.055, 0.07), new(8, 0.27, 0.52, 0.04, 0.07), new(9, 0.615, 0.52, 0.055, 0.07), new(10, 0.73, 0.52, 0.04, 0.07),
        new(11, 0.35, 0.64, 0.10, 0.03), new(12, 0.65, 0.64, 0.10, 0.03),
        new(13, 0.385, 0.76, 0.055, 0.07), new(14, 0.27, 0.76, 0.04, 0.07), new(15, 0.615, 0.76, 0.055, 0.07), new(16, 0.73, 0.76, 0.04, 0.07),
        new(17, 0.35, 0.88, 0.10, 0.03), new(18, 0.65, 0.88, 0.10, 0.03), new(19, 0.35, 0.945, 0.10, 0.03), new(20, 0.65, 0.945, 0.10, 0.03),
    ];

    /// <summary>The body fills the picture below the head: zone-space y (0..1) to picture y.</summary>
    public static double PictureY(double zoneY) => 0.10 + 0.90 * zoneY;

    /// <summary>Left half of the outline (x, zone-space y): outer edge from the neck to the toes, then the inner edge back up to the crotch.</summary>
    public static readonly IReadOnlyList<(double X, double Y)> Outer =
    [
        (0.45, -0.03), (0.44, 0.02), (0.32, 0.04), (0.25, 0.07), (0.26, 0.18), (0.30, 0.30), (0.25, 0.38), (0.22, 0.50),
        (0.25, 0.64), (0.23, 0.74), (0.31, 0.88), (0.30, 0.94), (0.26, 0.975), (0.34, 0.995),
    ];

    public static readonly IReadOnlyList<(double X, double Y)> Inner =
    [
        (0.45, 0.995), (0.46, 0.94), (0.41, 0.88), (0.46, 0.74), (0.46, 0.64), (0.49, 0.50), (0.50, 0.44),
    ];

    /// <summary>Soft contour lines of the back (left half, mirrored): shoulder blade, gluteal fold, knee crease, calf, Achilles tendon.</summary>
    public static readonly IReadOnlyList<IReadOnlyList<(double X, double Y)>> Detail =
    [
        [(0.45, 0.06), (0.38, 0.10), (0.41, 0.16)],
        [(0.27, 0.44), (0.38, 0.47), (0.49, 0.45)],
        [(0.28, 0.64), (0.37, 0.66), (0.46, 0.64)],
        [(0.29, 0.70), (0.32, 0.77), (0.39, 0.80), (0.44, 0.74)],
        [(0.38, 0.84), (0.385, 0.91)],
    ];

    /// <summary>The whole closed outline, left side down, right side (mirrored) up.</summary>
    public static IReadOnlyList<(double X, double Y)> Outline()
    {
        var pts = new List<(double X, double Y)>(Outer);
        pts.AddRange(Inner);
        pts.AddRange(Enumerable.Reverse(Inner).Select(p => (1 - p.X, p.Y)));
        pts.AddRange(Enumerable.Reverse(Outer).Select(p => (1 - p.X, p.Y)));
        return pts;
    }

    /// <summary>The nearest zone to a point of the picture, or null when the point is not near any (same rule as the phone).</summary>
    public static int? HitTest(double x, double pictureY)
    {
        var y = (pictureY - 0.10) / 0.90;
        Spot? best = null;
        var bestD = double.MaxValue;
        foreach (var s in Spots)
        {
            var dx = (x - s.Cx) / s.Rx;
            var dy = (y - s.Cy) / s.Ry;
            var d = dx * dx + dy * dy;
            if (d < bestD) { bestD = d; best = s; }
        }
        return best is not null && bestD <= 1.8 ? best.Id : null;
    }
}
