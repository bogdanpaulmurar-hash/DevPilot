namespace DevPilot.Core.Rehab;

/// <summary>A numbness zone of the foot. Ids and names are those of the phone app, so both write the same journal text.</summary>
public sealed record FootSpot(int Id, string Name, string English, int Panel, double Cx, double Cy, double Rx, double Ry);

/// <summary>One cubic piece of a foot outline: two control points and the end point, in unit coordinates.</summary>
public readonly record struct Bezier((double X, double Y) C1, (double X, double Y) C2, (double X, double Y) End);

/// <summary>The foot seen from below (panel 0), the side (1) and above (2), drawn for the right foot; the left foot is the mirror image.</summary>
public static class FootFigure
{
    public static readonly IReadOnlyList<FootSpot> Spots =
    [
        new(1, "talpă: haluce", "sole: big toe", 0, 0.74, 0.12, 0.08, 0.055),
        new(2, "talpă: degetele 2-3", "sole: toes 2-3", 0, 0.52, 0.11, 0.07, 0.05),
        new(3, "talpă: degetele 4-5", "sole: toes 4-5", 0, 0.33, 0.15, 0.07, 0.05),
        new(4, "talpă: pernuță interior", "sole: ball, inner", 0, 0.68, 0.28, 0.07, 0.05),
        new(5, "talpă: pernuță mijloc", "sole: ball, middle", 0, 0.50, 0.28, 0.06, 0.05),
        new(6, "talpă: pernuță exterior", "sole: ball, outer", 0, 0.33, 0.30, 0.06, 0.05),
        new(7, "talpă: arc interior", "sole: arch, inner", 0, 0.63, 0.52, 0.06, 0.07),
        new(8, "talpă: mijloc", "sole: middle", 0, 0.46, 0.48, 0.06, 0.07),
        new(9, "talpă: margine exterioară față", "sole: outer edge, front", 0, 0.26, 0.46, 0.05, 0.06),
        new(10, "talpă: margine exterioară spate", "sole: outer edge, back", 0, 0.28, 0.64, 0.05, 0.06),
        new(11, "talpă: călcâi exterior", "sole: heel, outer", 0, 0.38, 0.84, 0.08, 0.06),
        new(12, "talpă: călcâi interior", "sole: heel, inner", 0, 0.58, 0.84, 0.08, 0.06),
        new(13, "talpă: centrul călcâiului", "sole: heel centre", 0, 0.48, 0.74, 0.07, 0.05),
        new(14, "lateral: gleznă (maleola)", "side: ankle bone", 1, 0.30, 0.26, 0.09, 0.07),
        new(15, "lateral: tendon Ahile / spate", "side: Achilles tendon / back", 1, 0.12, 0.45, 0.04, 0.07),
        new(16, "lateral: călcâi spate", "side: heel, back", 1, 0.15, 0.68, 0.05, 0.06),
        new(17, "lateral: călcâi jos", "side: heel, bottom", 1, 0.30, 0.80, 0.07, 0.04),
        new(18, "lateral: marginea labei spate", "side: foot edge, back", 1, 0.45, 0.70, 0.07, 0.045),
        new(19, "lateral: marginea labei mijloc", "side: foot edge, middle", 1, 0.62, 0.72, 0.07, 0.045),
        new(20, "lateral: baza degetului mic", "side: base of little toe", 1, 0.78, 0.70, 0.05, 0.05),
        new(21, "lateral: degetul mic", "side: little toe", 1, 0.89, 0.72, 0.04, 0.05),
        new(22, "sus: haluce", "top: big toe", 2, 0.28, 0.11, 0.08, 0.055),
        new(23, "sus: degetele 2-3", "top: toes 2-3", 2, 0.48, 0.11, 0.07, 0.05),
        new(24, "sus: degetele 4-5", "top: toes 4-5", 2, 0.67, 0.15, 0.07, 0.05),
        new(25, "sus: dosul labei interior", "top: instep, inner", 2, 0.32, 0.38, 0.07, 0.09),
        new(26, "sus: dosul labei mijloc", "top: instep, middle", 2, 0.50, 0.38, 0.06, 0.09),
        new(27, "sus: dosul labei exterior", "top: instep, outer", 2, 0.68, 0.40, 0.06, 0.09),
        new(28, "sus: gleznă față", "top: front of the ankle", 2, 0.46, 0.72, 0.10, 0.07),
    ];

    /// <summary>Starting point and cubic pieces of the outline of a panel; <paramref name="left"/> mirrors it for the left foot.</summary>
    public static ((double X, double Y) Start, IReadOnlyList<Bezier> Pieces) Outline(int panel, bool left)
    {
        double X(double v) => left ? 1 - v : v;
        (double, double) P(double x, double y) => (X(x), y);
        Bezier B(double x1, double y1, double x2, double y2, double x, double y) => new(P(x1, y1), P(x2, y2), P(x, y));
        Bezier Line(double x0, double y0, double x1, double y1) => B(x0 + (x1 - x0) / 3, y0 + (y1 - y0) / 3, x0 + 2 * (x1 - x0) / 3, y0 + 2 * (y1 - y0) / 3, x1, y1);
        if (panel == 1)
        {
            // side view: heel left, toes right; the leg stub goes up at the ankle
            return (P(0.12, 0.72), [
                B(0.08, 0.55, 0.14, 0.30, 0.18, 0.08), Line(0.18, 0.08, 0.44, 0.08),
                B(0.46, 0.30, 0.52, 0.42, 0.68, 0.48), B(0.80, 0.52, 0.92, 0.58, 0.96, 0.68),
                B(0.98, 0.78, 0.92, 0.82, 0.84, 0.82), B(0.70, 0.82, 0.62, 0.74, 0.50, 0.74),
                B(0.40, 0.74, 0.34, 0.86, 0.22, 0.87), B(0.12, 0.88, 0.08, 0.80, 0.12, 0.72)]);
        }
        // sole (big toe to the right) or top (panel 2: big toe to the left): five toes, narrow arch, round heel
        double V(double v) => panel == 2 ? 1 - v : v;
        Bezier C(double x1, double y1, double x2, double y2, double x, double y) => B(V(x1), y1, V(x2), y2, V(x), y);
        return (P(V(0.48), 0.97), [
            C(0.68, 0.97, 0.72, 0.84, 0.66, 0.70), C(0.64, 0.62, 0.66, 0.54, 0.72, 0.44),
            C(0.80, 0.36, 0.86, 0.30, 0.86, 0.20), C(0.86, 0.08, 0.68, 0.02, 0.62, 0.13),
            C(0.61, 0.05, 0.50, 0.05, 0.49, 0.13), C(0.48, 0.08, 0.39, 0.08, 0.38, 0.16),
            C(0.37, 0.12, 0.29, 0.12, 0.28, 0.20), C(0.27, 0.16, 0.19, 0.17, 0.18, 0.26),
            C(0.16, 0.40, 0.22, 0.52, 0.24, 0.60), C(0.26, 0.72, 0.24, 0.84, 0.30, 0.90),
            C(0.34, 0.96, 0.40, 0.97, 0.48, 0.97)]);
    }

    /// <summary>Spot centre in the picture of a panel, mirrored for the left foot.</summary>
    public static (double X, double Y) Centre(FootSpot s, bool left) => (left ? 1 - s.Cx : s.Cx, s.Cy);

    /// <summary>The nearest spot of a panel to a point (unit coordinates), or null when none is near (same rule as the phone).</summary>
    public static int? HitTest(int panel, bool left, double x, double y)
    {
        FootSpot? best = null;
        var bestD = double.MaxValue;
        foreach (var s in Spots.Where(s => s.Panel == panel))
        {
            var c = Centre(s, left);
            var dx = (x - c.X) / s.Rx; var dy = (y - c.Y) / s.Ry;
            var d = dx * dx + dy * dy;
            if (d < bestD) { bestD = d; best = s; }
        }
        return best is not null && bestD <= 1.8 ? best.Id : null;
    }
}
