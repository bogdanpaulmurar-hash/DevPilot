namespace DevPilot.Core.Breaks;

/// <summary>Joint angles of the stick figure at one moment (degrees; see <see cref="FigureMath"/> for the conventions).</summary>
public sealed class FigurePose
{
    // Layout: 0 hipX, 1 hipY, 2 torso, 3-4 arm1 (shoulder, elbow), 5-6 arm2, 7-9 leg1 (thigh, knee, foot), 10-12 leg2, 13 pelvis half-width
    public const int Length = 14;

    public double[] V { get; }
    /// <summary>Props as x, y, radius triples (a ball, a wheel, a breath ring).</summary>
    public double[] Props { get; }

    public FigurePose(double[] v, double[] props)
    {
        V = v;
        Props = props;
    }

    public static FigurePose Make(double hx = 60, double hy = 50, double torso = 0,
        (double S, double E)? a1 = null, (double S, double E)? a2 = null,
        (double T, double K, double F)? l1 = null, (double T, double K, double F)? l2 = null,
        double pw = 0, params double[] props)
    {
        var arm1 = a1 ?? (5, 10);
        var arm2 = a2 ?? (5, 10);
        var leg1 = l1 ?? (0, 0, 0);
        var leg2 = l2 ?? (0, 0, 0);
        return new FigurePose([hx, hy, torso, arm1.S, arm1.E, arm2.S, arm2.E, leg1.T, leg1.K, leg1.F, leg2.T, leg2.K, leg2.F, pw], props);
    }

    public static FigurePose Lerp(FigurePose a, FigurePose b, double k)
    {
        var v = new double[Length];
        for (int i = 0; i < Length; i++) v[i] = a.V[i] + (b.V[i] - a.V[i]) * k;
        int n = Math.Min(a.Props.Length, b.Props.Length);
        var p = new double[n];
        for (int i = 0; i < n; i++) p[i] = a.Props[i] + (b.Props[i] - a.Props[i]) * k;
        return new FigurePose(v, p);
    }
}

public sealed record FigureKey(double At, FigurePose Pose);

/// <summary>Segment lengths (the animation seen from above uses shorter legs).</summary>
public sealed record FigureLens(double Torso = 30, double HeadR = 6, double Neck = 9, double UpperArm = 14, double Forearm = 13,
    double Thigh = 20, double Shin = 20, double Foot = 7);

public sealed record FigureAnimation(string Id, string Name, FigureLens Lens, IReadOnlyList<double[]> Scene, IReadOnlyList<FigureKey> Keys)
{
    public double Duration => Keys[^1].At;
}

public readonly record struct FigurePoint(double X, double Y);

/// <summary>One frame, ready to draw in a 160 × 115 view box that starts at y = -15.</summary>
public sealed record FigureFrame(IReadOnlyList<FigurePoint[]> Lines, FigurePoint Head, double HeadRadius, IReadOnlyList<double[]> Props);

public static class FigureMath
{
    public const double ViewX = 0, ViewY = -15, ViewWidth = 160, ViewHeight = 115;
    private const double Rad = Math.PI / 180;

    public static double Ease(double x) => x * x * (3 - 2 * x);

    /// <summary>The pose at <paramref name="seconds"/>, looping.</summary>
    public static FigurePose Sample(FigureAnimation anim, double seconds)
    {
        var keys = anim.Keys;
        double total = anim.Duration;
        double x = total > 0 ? seconds % total : 0;
        if (x < 0) x += total;
        for (int i = 1; i < keys.Count; i++)
        {
            if (x > keys[i].At) continue;
            var a = keys[i - 1];
            var b = keys[i];
            double k = b.At == a.At ? 1 : Ease((x - a.At) / (b.At - a.At));
            return FigurePose.Lerp(a.Pose, b.Pose, k);
        }
        return keys[^1].Pose;
    }

    /// <summary>
    /// Forward kinematics. Torso: degrees from straight up, positive leans to the right. Arms and legs: degrees from straight
    /// down, positive swings to the right; the elbow adds to the arm angle and the knee subtracts from the thigh angle;
    /// the foot angle is from horizontal (positive points the toes down).
    /// </summary>
    public static FigureFrame Compute(FigureAnimation anim, FigurePose p)
    {
        var L = anim.Lens;
        var v = p.V;
        var hip = new FigurePoint(v[0], v[1]);
        double to = v[2] * Rad;
        var shoulder = new FigurePoint(hip.X + L.Torso * Math.Sin(to), hip.Y - L.Torso * Math.Cos(to));
        var head = new FigurePoint(shoulder.X + L.Neck * Math.Sin(to), shoulder.Y - L.Neck * Math.Cos(to));
        var lines = new List<FigurePoint[]> { new[] { hip, shoulder } };
        foreach (int i in new[] { 3, 5 })
        {
            var elbow = Along(shoulder, v[i], L.UpperArm);
            var hand = Along(elbow, v[i] + v[i + 1], L.Forearm);
            lines.Add([shoulder, elbow, hand]);
        }
        foreach (int i in new[] { 7, 10 })
        {
            double side = i == 7 ? -1 : 1;
            var joint = new FigurePoint(hip.X + side * v[13], hip.Y);
            var knee = Along(joint, v[i], L.Thigh);
            var ankle = Along(knee, v[i] - v[i + 1], L.Shin);
            var toe = new FigurePoint(ankle.X + L.Foot * Math.Cos(v[i + 2] * Rad), ankle.Y + L.Foot * Math.Sin(v[i + 2] * Rad));
            lines.Add([hip, joint, knee, ankle, toe]);
        }
        var props = new List<double[]>();
        for (int i = 0; i + 2 < p.Props.Length; i += 3) props.Add([p.Props[i], p.Props[i + 1], p.Props[i + 2]]);
        return new FigureFrame(lines, head, L.HeadR, props);
    }

    private static FigurePoint Along(FigurePoint from, double degFromDown, double length) =>
        new(from.X + length * Math.Sin(degFromDown * Rad), from.Y + length * Math.Cos(degFromDown * Rad));
}

/// <summary>The animations of the exercise library. Ids are stored in the configuration; never rename one.</summary>
public static class FigureAnimations
{
    public const string SeatedHeelRaise = "seated-heel-raise";
    public const string WallWheel = "wall-wheel";
    public const string Walk = "walk";
    public const string LegsUp = "legs-up";
    public const string Bridge = "bridge";
    public const string KneeSqueeze = "knee-squeeze";
    public const string KneeDrop = "knee-drop";
    public const string CalmBreathing = "calm-breathing";
    public const string BirdDog = "bird-dog";
    public const string DeadBug = "dead-bug";
    public const string HipHinge = "hip-hinge-wall";
    public const string ProneElbows = "prone-elbows";
    public const string StandingExtension = "standing-extension";
    public const string KneeToChest = "knee-to-chest";
    public const string StepRaise = "step-calf-raise";
    public const string KneeDrive = "banister-knee-drive";
    public const string BallPress = "seated-ball-press";
    public const string LyingBallPress = "lying-ball-press";
    public const string PeanutKneePull = "peanut-knee-pull";
    public const string LegCrossPull = "leg-cross-pull";
    public const string StrapLegRaise = "strap-leg-raise";
    public const string SitToStandBall = "sit-to-stand-ball";
    public const string HeelSlide = "heel-slide";
    public const string SideBridgeKnees = "side-bridge-knees";
    public const string StandTall = "stand-tall";
    public const string ShoulderRolls = "shoulder-rolls";
    public const string DeskCalfRaise = "desk-calf-raise";
    public const string DrinkWater = "drink-water";
    public const string RestEyes = "rest-eyes";
    public const string AbBrace = "ab-brace";
    public const string GluteSqueeze = "glute-squeeze";
    public const string ToeHeel = "toe-heel";

    private static readonly double[][] Floor90 = [[10, 90, 150, 90]];

    public static IReadOnlyList<FigureAnimation> All { get; } = Build();

    public static FigureAnimation? Find(string? id) =>
        string.IsNullOrWhiteSpace(id) ? null : All.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));

    private static FigurePose P(double hx = 60, double hy = 50, double to = 0, (double, double)? a1 = null, (double, double)? a2 = null,
        (double, double, double)? l1 = null, (double, double, double)? l2 = null, double pw = 0, params double[] props) =>
        FigurePose.Make(hx, hy, to, a1, a2, l1, l2, pw, props);

    private static FigureKey K(double at, FigurePose p) => new(at, p);

    private static List<FigureAnimation> Build()
    {
        // Seated heel raise: knees rise a little, heels lift, a ball between the knees.
        var seatRest = P(60, 50, 0, (12, 70), (12, 70), (90, 90, 0), (90, 90, 0), 0, 80, 50, 4);
        var seatUp = P(60, 50, -2, (12, 70), (12, 70), (105, 98.5, 40), (105, 98.5, 40), 0, 79.3, 44.8, 4);
        var heel = new FigureAnimation(SeatedHeelRaise, "Seated heel raise with a ball between the knees", new FigureLens(),
            [[10, 70, 150, 70], [46, 52, 68, 52], [46, 52, 46, 26], [48, 52, 48, 70], [66, 52, 66, 70]],
            [K(0, seatRest), K(1, seatRest), K(1.8, seatUp), K(5, seatUp), K(5.8, seatRest), K(7, seatRest)]);

        // Wall wheel reach: hands on a wheel against the wall, rolling it up and back down.
        var wheelLow = P(72, 50, 4, (70, -5), (70, -5), null, null, 0, 95.5, 30, 3.5);
        var wheelHigh = P(72, 50, 10, (125, 5), (125, 5), null, null, 0, 95.5, 4, 3.5);
        var wall = new FigureAnimation(WallWheel, "Wall wheel reach", new FigureLens(), [[10, 90, 150, 90], [98, -15, 98, 90]],
            [K(0, wheelLow), K(1, wheelLow), K(3.5, wheelHigh), K(4.5, wheelHigh), K(7, wheelLow), K(8, wheelLow)]);

        // Walk: four key poses, mirrored.
        var w0 = P(60, 54, 3, (-25, 25), (25, 25), (28, 5, 0), (-22, 30, 15));
        var w1 = P(60, 50, 3, (0, 15), (0, 15), (0, 0, 0), (10, 60, 5));
        var w2 = P(60, 54, 3, (25, 25), (-25, 25), (-22, 30, 15), (28, 5, 0));
        var w3 = P(60, 50, 3, (0, 15), (0, 15), (10, 60, 5), (0, 0, 0));
        var walk = new FigureAnimation(Walk, "Walk", new FigureLens(), Floor90, [K(0, w0), K(0.5, w1), K(1, w2), K(1.5, w3), K(2, w0)]);

        // Lying on the back, lower legs on a chair or cushions; a ring shows the breathing.
        var legsIn = P(70, 82, -90, (80, 0), (80, 0), (160, 70, -20), (160, 70, -20), 0, 52, 77, 3);
        var legsOut = P(70, 82, -90, (80, 0), (80, 0), (160, 70, -20), (160, 70, -20), 0, 52, 77, 5);
        var legs = new FigureAnimation(LegsUp, "Lying on the back, lower legs raised", new FigureLens(),
            [[10, 86, 150, 86], [78, 66, 110, 66], [80, 66, 80, 86], [108, 66, 108, 86]], [K(0, legsIn), K(2.5, legsOut), K(5, legsIn)]);

        // Pelvic lift.
        var bridgeLow = P(70, 82, -90, (80, 0), (80, 0), (135, 110, 0), (135, 110, 0));
        var bridgeHigh = P(70, 70, -110, (80, 0), (80, 0), (100, 90, 0), (100, 90, 0));
        var bridge = new FigureAnimation(Bridge, "Pelvic lift (bridge)", new FigureLens(), [[10, 86, 150, 86]],
            [K(0, bridgeLow), K(1, bridgeLow), K(3, bridgeHigh), K(6, bridgeHigh), K(8, bridgeLow), K(9, bridgeLow)]);

        // Knee squeeze with a ball, lying.
        var sqOpen = P(70, 82, -90, (80, 0), (80, 0), (135, 110, 0), (135, 110, 0), 0, 84.1, 67.9, 4);
        var sqShut = P(70, 82, -90, (80, 0), (80, 0), (135, 110, 0), (135, 110, 0), 0, 84.1, 67.9, 3.2);
        var squeeze = new FigureAnimation(KneeSqueeze, "Knee squeeze with a ball (lying)", new FigureLens(), [[10, 86, 150, 86]],
            [K(0, sqOpen), K(1, sqOpen), K(2, sqShut), K(5, sqShut), K(6, sqOpen), K(7, sqOpen)]);

        // Knees to one side, seen from above (schematic).
        var top = new FigureLens(Thigh: 13, Shin: 13, Foot: 5);
        var dropMid = P(80, 50, 0, (-80, 0), (80, 0), (-3, 0, 0), (3, 0, 0), 7);
        var dropRight = P(80, 50, 0, (-80, 0), (80, 0), (38, 50, 0), (42, 50, 0), 7);
        var dropLeft = P(80, 50, 0, (-80, 0), (80, 0), (-42, -50, 0), (-38, -50, 0), 7);
        var drop = new FigureAnimation(KneeDrop, "Knees to one side, slowly (seen from above)", top, [[50, 8, 110, 8], [110, 8, 110, 92], [110, 92, 50, 92], [50, 92, 50, 8]],
            [K(0, dropMid), K(1.2, dropMid), K(3, dropRight), K(5, dropRight), K(7, dropMid), K(8, dropMid), K(10, dropLeft), K(12, dropLeft), K(14, dropMid)]);

        // Calm breathing, standing: a ring grows and shrinks at the chest.
        var breathIn = P(60, 50, 0, null, null, null, null, 0, 60, 30, 3);
        var breathOut = P(60, 50, 0, null, null, null, null, 0, 60, 30, 6);
        var breathing = new FigureAnimation(CalmBreathing, "Calm breathing", new FigureLens(), Floor90,
            [K(0, breathIn), K(4, breathOut), K(10, breathIn)]);

        // Bird dog (quadruped, seen from the side, head to the right): opposite arm and leg reach out level with the back.
        var quad = new FigureLens(Thigh: 27, Shin: 22, Foot: 6);
        var qRest = P(50, 55, 90, (0, 0), (0, 0), (0, 90, 90), (0, 90, 90));
        var qReach = P(50, 55, 90, (90, 0), (0, 0), (-90, 0, 60), (0, 90, 90));
        var bird = new FigureAnimation(BirdDog, "Bird dog (opposite arm and leg)", quad, [[10, 83, 150, 83]],
            [K(0, qRest), K(1, qRest), K(3, qReach), K(7, qReach), K(9, qRest), K(10, qRest)]);

        // Dead bug (lying on the back, head to the left): arms up and knees over hips; opposite arm overhead and leg out, low back kept still.
        var dbRest = P(70, 82, -90, (180, 0), (180, 0), (180, 90, 0), (180, 90, 0));
        var dbReach = P(70, 82, -90, (270, 0), (180, 0), (100, 0, 0), (180, 90, 0));
        var dead = new FigureAnimation(DeadBug, "Dead bug (opposite arm and leg)", new FigureLens(), [[10, 86, 150, 86]],
            [K(0, dbRest), K(1, dbRest), K(3.5, dbReach), K(5, dbReach), K(7.5, dbRest), K(8.5, dbRest)]);

        // Hip hinge at a wall: bottom travels back until it touches the wall, back stays straight, knees soft.
        var hUp = P(50, 50, 0, (10, 10), (10, 10), (0, 0, 0), (0, 0, 0));
        var hBack = P(44, 50.6, 45, (20, 10), (20, 10), (14, 10.6, 0), (14, 10.6, 0));
        var hinge = new FigureAnimation(HipHinge, "Hip hinge at the wall", new FigureLens(), [[10, 90, 150, 90], [38, -15, 38, 90]],
            [K(0, hUp), K(1, hUp), K(3.5, hBack), K(5, hBack), K(7.5, hUp), K(8.5, hUp)]);

        // Lying face down, rising onto the forearms (extension direction: only when a physiotherapist confirmed it eases the symptoms).
        var pFlat = P(40, 80, 88, (90, 0), (90, 0), (-90, 0, 0), (-90, 0, 0));
        var pElbows = P(40, 80, 65, (0, 90), (0, 90), (-90, 0, 0), (-90, 0, 0));
        var prone = new FigureAnimation(ProneElbows, "Lying face down, up on the elbows", new FigureLens(), [[10, 84, 150, 84]],
            [K(0, pFlat), K(1, pFlat), K(3, pElbows), K(8, pElbows), K(10, pFlat), K(11, pFlat)]);

        // Standing, hands at the small of the back, gently leaning back (extension direction).
        var sUp = P(60, 50, 0, (-35, 85), (-35, 85), (0, 0, 0), (0, 0, 0));
        var sBack = P(62, 50, -13, (-35, 85), (-35, 85), (0, 0, 0), (0, 0, 0));
        var standExt = new FigureAnimation(StandingExtension, "Standing, leaning back with hands on the hips", new FigureLens(), Floor90,
            [K(0, sUp), K(1, sUp), K(3, sBack), K(5, sBack), K(7, sUp), K(8, sUp)]);

        // One knee to the chest, lying (flexion direction).
        var kUp = P(70, 82, -90, (80, 0), (80, 0), (135, 110, 0), (135, 110, 0));
        var kChest = P(70, 82, -90, (131, 0), (80, 0), (215, 120, 0), (135, 110, 0));
        var kneeChest = new FigureAnimation(KneeToChest, "One knee to the chest (lying)", new FigureLens(), [[10, 86, 150, 86]],
            [K(0, kUp), K(1, kUp), K(3, kChest), K(6, kChest), K(8, kUp), K(9, kUp)]);

        // Calf raise on a step, hand on a rail: up on the toes, down onto the soles.
        var rail = new double[][] { [10, 90, 150, 90], [70, 34, 95, 34], [95, 34, 95, 90] };
        var stepDown = P(50, 50, 0, (56, 0), (56, 0), (0, 0, 0), (0, 0, 0));
        var stepUp = P(52.5, 44.6, 0, (43, 0), (43, 0), (0, 0, 50), (0, 0, 50));
        var stepRaise = new FigureAnimation(StepRaise, "Calf raise on a step", new FigureLens(), rail,
            [K(0, stepDown), K(1, stepDown), K(2.5, stepUp), K(3.5, stepUp), K(5, stepDown), K(6, stepDown)]);

        // Knee drive at a banister: arms take part of the weight, trunk leans slightly forward, one knee lifts like a punch bag strike.
        var kdDown = P(60, 50, 15, (56, 0), (56, 0), (0, 0, 0), (0, 0, 0));
        var kdUp = P(60, 50, 15, (56, 0), (56, 0), (0, 0, 0), (80, 90, 60));
        var drive = new FigureAnimation(KneeDrive, "Knee drive at a banister", new FigureLens(), [[10, 90, 150, 90], [90, 36, 130, 36], [128, 36, 128, 90]],
            [K(0, kdDown), K(0.8, kdDown), K(1.6, kdUp), K(2.4, kdUp), K(3.2, kdDown), K(4, kdDown), K(4.8, kdDown)]);

        // Seated, a ball pressed forward with straight arms while the belly is braced and the spine grows tall.
        var chair = new double[][] { [10, 70, 150, 70], [46, 52, 68, 52], [46, 52, 46, 26], [48, 52, 48, 70], [66, 52, 66, 70] };
        var bpHold = P(60, 50, 0, (70, 20), (70, 20), (90, 90, 0), (90, 90, 0), 0, 90, 24, 7);
        var bpPress = P(60, 50, 0, (90, 0), (90, 0), (90, 90, 0), (90, 90, 0), 0, 94, 20, 7);
        var press = new FigureAnimation(BallPress, "Seated ball press", new FigureLens(), chair,
            [K(0, bpHold), K(1, bpHold), K(2.5, bpPress), K(5.5, bpPress), K(7, bpHold), K(8, bpHold)]);

        // Lying, ball on the knees: the palms push the ball away, the belly stays braced and the spine lengthens.
        var armsLong = new FigureLens(UpperArm: 16, Forearm: 16);
        var lbHold = P(70, 82, -90, (184.2, -75.9), (184.2, -75.9), (205, 105, 0), (205, 105, 0), 0, 60, 56, 8);
        var lbPress = P(70, 82, -90, (159.9, -31.4), (159.9, -31.4), (205, 105, 0), (205, 105, 0), 0, 64, 52, 8);
        var lyingBall = new FigureAnimation(LyingBallPress, "Lying, pressing a ball on the knees", armsLong, [[10, 86, 150, 86]],
            [K(0, lbHold), K(1, lbHold), K(2.5, lbPress), K(5.5, lbPress), K(7, lbHold), K(8, lbHold)]);

        // Peanut ball under the knees: pull the knees toward you and stretch them back, the ball rolling with the legs.
        var pbNear = P(70, 82, -90, (80, 0), (80, 0), (125, 30, 0), (125, 30, 0), 0, 88, 79, 8);
        var pbPull = P(70, 82, -90, (80, 0), (80, 0), (190, 100, 0), (190, 100, 0), 0, 78, 70, 8);
        var peanut = new FigureAnimation(PeanutKneePull, "Knees pulled in and stretched out on a peanut ball", new FigureLens(), [[10, 86, 150, 86]],
            [K(0, pbNear), K(1, pbNear), K(3.5, pbPull), K(4.5, pbPull), K(7, pbNear), K(8, pbNear)]);

        // One leg stays on the ball, the other ankle rests over the opposite knee; the leg on the ball draws it up (not toward the chest).
        var lcStart = P(70, 82, -90, (80, 0), (80, 0), (140, 60, 0), (200, 120, 0), 0, 92, 77, 8);
        var lcPull = P(70, 82, -90, (80, 0), (80, 0), (165, 60, 0), (225, 120, 0), 0, 85, 68, 8);
        var legCross = new FigureAnimation(LegCrossPull, "Ankle over the knee, drawn up with the leg on the ball", new FigureLens(), [[10, 86, 150, 86]],
            [K(0, lcStart), K(1, lcStart), K(3.5, lcPull), K(6, lcPull), K(8.5, lcStart), K(9.5, lcStart)]);

        // Straight leg raised as far as it goes without pain (a strap helps), the other leg bent on the ball.
        var srLow = P(70, 82, -90, (110, 0), (110, 0), (140, 60, 0), (95, 0, 0), 0, 92, 77, 8);
        var srHigh = P(70, 82, -90, (140, 0), (140, 0), (140, 60, 0), (150, 0, 0), 0, 92, 77, 8);
        var strapRaise = new FigureAnimation(StrapLegRaise, "Straight leg raised (strap), other leg on the ball", new FigureLens(), [[10, 86, 150, 86]],
            [K(0, srLow), K(1, srLow), K(3.5, srHigh), K(5, srHigh), K(7.5, srLow), K(8.5, srLow)]);

        // Sit to stand with a ball between the knees, up onto the toes, back onto the heels, sit down slowly.
        var ssSit = P(60, 50, 0, (12, 70), (12, 70), (90, 90, 0), (90, 90, 0), 0, 80, 50, 4);
        var ssMid = P(62, 38.3, 25, (60, 10), (60, 10), (50, 70, 0), (50, 70, 0), 0, 77.3, 50.9, 4);
        var ssStand = P(60, 30, 0, (10, 20), (10, 20), (0, 0, 0), (0, 0, 0), 0, 60, 50, 4);
        var ssToes = P(62, 24.6, 0, (10, 20), (10, 20), (0, 0, 50), (0, 0, 50), 0, 62, 44.6, 4);
        var sitStand = new FigureAnimation(SitToStandBall, "Sit to stand with a ball between the knees, up on the toes", new FigureLens(),
            [[10, 70, 150, 70], [46, 52, 68, 52], [46, 52, 46, 26], [48, 52, 48, 70], [66, 52, 66, 70]],
            [K(0, ssSit), K(1, ssSit), K(2.4, ssMid), K(3.6, ssStand), K(4.2, ssStand), K(5.2, ssToes), K(6.4, ssToes), K(7.4, ssStand), K(8.6, ssMid), K(10, ssSit), K(11, ssSit)]);

        // Heel slides, lying on the back (head to the left): one heel slides out until the leg is straight, back in, then the other.
        var hsBent = P(70, 82, -90, (90, 0), (90, 0), (135, 90, 0), (135, 90, 0));
        var hsOne = P(70, 82, -90, (90, 0), (90, 0), (90, 0, -60), (135, 90, 0));
        var hsTwo = P(70, 82, -90, (90, 0), (90, 0), (135, 90, 0), (90, 0, -60));
        var heelSlide = new FigureAnimation(HeelSlide, "Heel slides (lying on the back)", new FigureLens(), [[10, 86, 150, 86]],
            [K(0, hsBent), K(1, hsBent), K(3.5, hsOne), K(4.5, hsOne), K(7, hsBent), K(8, hsBent), K(10.5, hsTwo), K(11.5, hsTwo), K(14, hsBent), K(15, hsBent)]);

        // Side bridge from the knees, seen from the front: forearm on the floor, hips lift until shoulders, hips and knees line up.
        var sbLens = new FigureLens(Shin: 5);
        var sbDown = P(70, 84, -66, (0, -90), (0, -90), (84, 0, 0), (84, 0, 0));
        var sbUp = P(70, 72, -90, (0, -90), (0, -90), (46, 0, 0), (46, 0, 0));
        var sideBridge = new FigureAnimation(SideBridgeKnees, "Side bridge from the knees", sbLens, [[10, 86, 150, 86]],
            [K(0, sbDown), K(1, sbDown), K(3, sbUp), K(7, sbUp), K(9, sbDown), K(10, sbDown)]);

        // Standing: slouched, then tall with the shoulders back and the head level.
        var stSlouch = P(60, 50, 13, (22, 18), (22, 18), (0, 0, 0), (0, 0, 0));
        var stTall = P(60, 50, 0, (-6, 6), (-6, 6), (0, 0, 0), (0, 0, 0));
        var standTall = new FigureAnimation(StandTall, "Stand and reset posture", new FigureLens(), Floor90,
            [K(0, stSlouch), K(1, stSlouch), K(3, stTall), K(7, stTall), K(9, stSlouch), K(10, stSlouch)]);

        // Shoulder rolls: the arms hang and swing in a small circle, as the shoulders roll.
        var sr0 = P(60, 50, 0, (0, 0), (0, 0), (0, 0, 0), (0, 0, 0));
        var sr1 = P(60, 50, 0, (-35, 15), (-35, 15), (0, 0, 0), (0, 0, 0));
        var sr2 = P(60, 50, 0, (-10, -10), (-10, -10), (0, 0, 0), (0, 0, 0));
        var sr3 = P(60, 50, 0, (30, 20), (30, 20), (0, 0, 0), (0, 0, 0));
        var shoulderRolls = new FigureAnimation(ShoulderRolls, "Shoulder rolls", new FigureLens(), Floor90,
            [K(0, sr0), K(1.5, sr1), K(3, sr2), K(4.5, sr3), K(6, sr0)]);

        // Calf raises at the desk: hands on the desk, up on the toes and down.
        var desk = new double[][] { [10, 90, 150, 90], [76, 40, 112, 40], [112, 40, 112, 90] };
        var deskDown = P(50, 50, 0, (56, 0), (56, 0), (0, 0, 0), (0, 0, 0));
        var deskUp = P(52.5, 44.6, 0, (43, 0), (43, 0), (0, 0, 50), (0, 0, 50));
        var deskCalf = new FigureAnimation(DeskCalfRaise, "Calf raises at the desk", new FigureLens(), desk,
            [K(0, deskDown), K(1, deskDown), K(2.5, deskUp), K(3.5, deskUp), K(5, deskDown), K(6, deskDown)]);

        // Drink water: one hand brings a glass to the mouth and back.
        var dwDown = P(60, 50, 0, (0, 0), (0, 0), (0, 0, 0), (0, 0, 0));
        var dwUp = P(60, 50, -5, (70, 100), (0, 0), (0, 0, 0), (0, 0, 0));
        var drink = new FigureAnimation(DrinkWater, "Drink water", new FigureLens(), Floor90,
            [K(0, dwDown), K(1, dwDown), K(2.5, dwUp), K(4, dwUp), K(5.5, dwDown), K(7, dwDown)]);

        // Rest the eyes: a distant object (a ring) grows as the eyes focus on it.
        var eNear = P(60, 50, 0, (0, 0), (0, 0), (0, 0, 0), (0, 0, 0), 0, 135, 18, 2);
        var eFar = P(60, 50, 0, (0, 0), (0, 0), (0, 0, 0), (0, 0, 0), 0, 135, 18, 6);
        var eyes = new FigureAnimation(RestEyes, "Rest your eyes (look far away)", new FigureLens(), Floor90,
            [K(0, eNear), K(2, eFar), K(8, eFar), K(10, eNear)]);

        // Abdominal bracing: hands on the belly, a ring tightens around it.
        var abLoose = P(60, 50, 0, (-35, 85), (-35, 85), (0, 0, 0), (0, 0, 0), 0, 62, 38, 9);
        var abTight = P(60, 50, 0, (-35, 85), (-35, 85), (0, 0, 0), (0, 0, 0), 0, 62, 38, 4);
        var brace = new FigureAnimation(AbBrace, "Abdominal bracing", new FigureLens(), Floor90,
            [K(0, abLoose), K(1, abLoose), K(2.5, abTight), K(6, abTight), K(7.5, abLoose), K(9, abLoose)]);

        // Glute squeeze: standing, a ring shows the squeeze at the buttocks.
        var glLoose = P(60, 50, 0, (0, 0), (0, 0), (0, 0, 0), (0, 0, 0), 0, 51, 52, 9);
        var glTight = P(60, 50, 0, (0, 0), (0, 0), (0, 0, 0), (0, 0, 0), 0, 51, 52, 4);
        var glutes = new FigureAnimation(GluteSqueeze, "Glute squeeze", new FigureLens(), Floor90,
            [K(0, glLoose), K(1, glLoose), K(2, glTight), K(5, glTight), K(6, glLoose), K(7, glLoose)]);

        // Toe and heel, alternating: toes up with the heels down, then up on the toes.
        var thFlat = P(60, 50, 0, (0, 0), (0, 0), (0, 0, 0), (0, 0, 0));
        var thToes = P(60, 50, 0, (0, 0), (0, 0), (0, 0, -35), (0, 0, -35));
        var thHeels = P(60, 44.6, 0, (0, 0), (0, 0), (0, 0, 50), (0, 0, 50));
        var toeHeel = new FigureAnimation(ToeHeel, "Toe and heel, alternating", new FigureLens(), Floor90,
            [K(0, thFlat), K(1, thFlat), K(2, thToes), K(4, thToes), K(5, thFlat), K(6, thFlat), K(7, thHeels), K(9, thHeels), K(10, thFlat), K(11, thFlat)]);

        return [heel, wall, walk, legs, bridge, squeeze, drop, breathing, bird, dead, hinge, prone, standExt, kneeChest, stepRaise, drive, press, lyingBall, peanut, legCross, strapRaise, sitStand, heelSlide, sideBridge, standTall, shoulderRolls, deskCalf, drink, eyes, brace, glutes, toeHeel];
    }
}
