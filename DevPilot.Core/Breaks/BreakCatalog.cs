using DevPilot.Models;

namespace DevPilot.Core.Breaks;

/// <summary>
/// Suggested exercises, rules and presets, plus the repair of loaded break settings.
/// The suggestions are general, low-risk movements; the page says to confirm them with a physiotherapist.
/// </summary>
public static class BreakCatalog
{
    public const int CurrentSeed = 10;

    public const string ExWalk = "sx-walk";
    public const string ExStand = "sx-stand";
    public const string ExLegsUp = "sx-legs-up";
    public const string ExBreathing = "sx-breath";
    public const string ExShoulders = "sx-shoulders";
    public const string ExCalves = "sx-calves";
    public const string ExWater = "sx-water";
    public const string ExEyes = "sx-eyes";
    public const string ExHeelBall = "sx-heel-ball";
    public const string ExWallWheel = "sx-wall-wheel";
    public const string ExBridge = "sx-bridge";
    public const string ExSqueeze = "sx-squeeze";
    public const string ExKneeDrop = "sx-knee-drop";
    public const string ExBirdDog = "sx-bird-dog";
    public const string ExDeadBug = "sx-dead-bug";
    public const string ExHinge = "sx-hip-hinge";
    public const string ExBrace = "sx-brace";
    public const string ExGlutes = "sx-glutes";
    public const string ExProne = "sx-prone-elbows";
    public const string ExStandExt = "sx-standing-ext";
    public const string ExKneeChest = "sx-knee-chest";
    public const string ExStepRaise = "sx-step-raise";
    public const string ExToeHeel = "sx-toe-heel";
    public const string ExKneeDrive = "sx-knee-drive";
    public const string ExBallPress = "sx-ball-press";
    public const string ExLyingBall = "sx-lying-ball";
    public const string ExPeanutPull = "sx-peanut-pull";
    public const string ExLegCross = "sx-leg-cross";
    public const string ExStrapRaise = "sx-strap-raise";
    public const string ExSitStand = "sx-sit-stand-ball";
    public const string ExHeelSlide = "sx-heel-slide";
    public const string ExClamshell = "sx-clamshell";
    public const string ExSidePlankKnees = "sx-side-plank-knees";

    public const string StrapRaiseStepsV1 = "Lie on your back with one leg bent, the calf on the ball. Put a strap around the foot of the other leg, which stays fully straight.\nPull the straight leg up with the hands as far as it goes without pain, then lower it slowly.\nSeveral sets, then change legs.\nWorks: stretches the back of the thigh and the calf (hamstrings, calf); the abdominals keep the back still.";
    public const string StrapRaiseSteps = "Lie on your back, both calves resting on the ball, legs straight. Put a strap around the foot of one leg.\nPull that straight leg up with the strap, using the arms so the leg muscles can stay relaxed; the knee stays straight. Go only as far as it does not hurt, hold briefly, lower slowly.\n2 sets per leg; the other leg rests on the ball.\nWorks: stretches the back of the thigh and the calf (hamstrings, calf); the abdominals keep the back still.";
    public const string LegCrossStepsV1 = "Lie on your back with one leg resting on the ball. Cross the other ankle over the knee of the leg on the ball.\nUse the leg on the ball to draw the crossed leg up (up, not toward the chest) until you feel a stretch in the buttock.\nStay within the range that does not hurt; several sets, then change legs.\nWorks: stretches the deep buttock muscles (piriformis) and hip rotators.";
    public const string LegCrossSteps = "Lie on your back with one leg resting on the ball. Cross the other ankle over the knee of the leg on the ball (a strap around the crossed foot helps).\nRoll the ball slowly with the leg that rests on it, drawing the crossed leg up (up, not toward the chest) until you feel a stretch in the buttock. Slow and controlled.\nStay within the range that does not hurt; several sets, then change legs.\nWorks: stretches the deep buttock muscles (piriformis) and hip rotators.";

    public const string DirNeutral = "neutral";
    public const string DirExtension = "extension";
    public const string DirFlexion = "flexion";

    /// <summary>First line of the exercises that bend the spine one way: they ship switched off.</summary>
    public const string DirectionalWarning = "Only if your physiotherapist found that this direction of movement eases your symptoms; otherwise leave this exercise switched off.";

    public const string RulePosture = "sr-posture";
    public const string RuleBreak = "sr-break";
    public const string RuleSession = "sr-session";

    public const string PresetGentle = "builtin-gentle";
    public const string PresetNormal = "builtin-normal";
    public const string PresetLight = "builtin-light";
    public const string PresetMine = "builtin-mine";
    public const string PresetHome = "builtin-home";

    public const string BridgeStepsV1 = "Lie on your back, knees bent, feet flat on the floor.\nLift the pelvis slowly, hold, lower slowly.\nStop before any pain.";

    /// <summary>Shown on the page and on the overlay.</summary>
    public const string Disclaimer =
        "General suggestions, not medical advice. Check them with your physiotherapist or doctor, and stop any movement that causes pain.";

    public const string BridgeSteps = "Lie on your back, knees bent, feet flat on the floor.\nKeep the belly and back braced, lift the pelvis up and hold as long as is comfortable.\nLower slowly and repeat for a few sets.\nWorks: glutes, hamstrings and back extensors, with the abdominals bracing. Stop before any pain.";

    public static List<BreakExercise> SuggestedExercises() =>
    [
        Ex(ExWalk, "Walk", 180, "Stand up slowly, using the desk if needed.\nWalk at an easy pace (corridor, to the window, get water).\nKeep your back upright, look ahead, relax the shoulders.", FigureAnimations.Walk),
        Ex(ExStand, "Stand and reset posture", 60, "Stand with feet hip-width apart, weight on both feet.\nLet the shoulders drop back and down; chin slightly in.\nBreathe calmly and shift your weight gently from one foot to the other.", FigureAnimations.StandTall),
        Ex(ExLegsUp, "Lie on your back, legs raised", 300, "Lie on your back on a mat or bed.\nRest the lower legs on a chair or cushions, knees and hips bent about 90°.\nArms by your side, breathe slowly. Get up by rolling onto your side first.", FigureAnimations.LegsUp),
        Ex(ExBreathing, "Calm breathing", 60, "Sit or stand upright.\nBreathe in through the nose for 4 seconds, letting the belly expand.\nBreathe out slowly for 6 seconds. Repeat.", FigureAnimations.CalmBreathing),
        Ex(ExShoulders, "Shoulder rolls and neck release", 60, "Roll both shoulders slowly backwards 10 times.\nTurn the head gently left and right, without forcing.\nKeep the lower back still.", FigureAnimations.ShoulderRolls),
        Ex(ExCalves, "Calf raises at the desk", 60, "Stand and hold the desk lightly.\nRise slowly onto your toes, then lower. 10–15 times.\nKeep the back straight; do not lean forward.", FigureAnimations.DeskCalfRaise),
        Ex(ExWater, "Drink water", 30, "Drink a glass of water.\nRefill the bottle for the next hour.", FigureAnimations.DrinkWater),
        Ex(ExEyes, "Rest your eyes", 30, "Look at something at least 6 m away for 20–30 seconds.\nBlink slowly a few times.", FigureAnimations.RestEyes),
        Ex(ExHeelBall, "Seated heel raise with a ball", 120, "Sit tall on the chair, a small ball between your knees.\nRise onto your toes and hold for 3 seconds.\nLower slowly. Keep breathing.", FigureAnimations.SeatedHeelRaise, sets: 2),
        Ex(ExWallWheel, "Wall wheel reach", 120, "Stand facing the wall, hands on the wheel at shoulder height.\nRoll the wheel slowly up the wall, only as far as it stays comfortable.\nRoll it back down. Do not arch the lower back.", FigureAnimations.WallWheel, sets: 2),
        Ex(ExBridge, "Pelvic lift", 60, BridgeSteps, FigureAnimations.Bridge, sets: 2, rest: 20),
        Ex(ExSqueeze, "Knee squeeze with a ball", 60, "Lie on your back, knees bent, a ball between the knees.\nSqueeze gently, hold for 5 seconds, release.\nBreathe normally.", FigureAnimations.KneeSqueeze, sets: 2, rest: 20),
        Ex(ExBirdDog, "Bird dog", 60, "On hands and knees, hands under the shoulders, knees under the hips, back flat, neck long.\nTighten the belly gently, then slide one arm forward and the opposite leg back until both are level with your back; do not let the hips rotate or the lower back sag.\nHold 3 seconds, return slowly and change sides.\nWorks: deep abdominal muscles, glutes, back extensors, shoulder stabilisers. Stop at the first discomfort.", FigureAnimations.BirdDog, sets: 2, rest: 20, direction: DirNeutral),
        Ex(ExDeadBug, "Dead bug", 60, "Lie on your back, arms up over the shoulders, hips and knees bent 90°, belly gently tightened so the lower back stays still on the floor.\nSlowly lower one arm overhead and the opposite leg out, without arching the back.\nReturn and change sides.\nWorks: deep abdominal muscles (transversus abdominis), hip flexors under control. Stop at the first discomfort.", FigureAnimations.DeadBug, sets: 2, rest: 20, direction: DirNeutral),
        Ex(ExHinge, "Hip hinge at the wall", 60, "Stand with your back to a wall, a hand-length away, feet hip-width apart, knees slightly bent.\nSend the hips straight back until they touch the wall; the back stays straight and the chest leans forward from the hips.\nPush through the feet to stand up, squeezing the glutes.\nWorks: glutes and hamstrings; practises bending without rounding the lower back.", FigureAnimations.HipHinge, sets: 2, rest: 20, direction: DirNeutral),
        Ex(ExBrace, "Abdominal bracing", 60, "Sit tall, or lie on your back with the knees bent.\nBreathe out and gently draw the belly in, as if closing a belt by one notch; do not hold your breath.\nHold 5–10 seconds while breathing normally, then relax. Repeat.\nWorks: deep abdominal muscles (transversus abdominis) and pelvic floor.", FigureAnimations.AbBrace, direction: DirNeutral),
        Ex(ExGlutes, "Glute squeeze", 60, "Stand upright, or lie on your back.\nSqueeze the buttocks together for 5 seconds; keep the back still, no arching.\nRelease slowly. Repeat.\nWorks: gluteus maximus.", FigureAnimations.GluteSqueeze, sets: 2, rest: 20, direction: DirNeutral),
        Ex(ExProne, "Lying face down, up on the elbows", 120, DirectionalWarning + "\nLie face down, then slowly prop yourself on your forearms, elbows under the shoulders, hips staying on the floor and the back relaxed.\nStay 10–20 seconds, lower slowly. Repeat a few times.\nStop if pain spreads down the leg or gets worse. Works: back extensors; stretches the abdominal wall.", FigureAnimations.ProneElbows, direction: DirExtension, enabled: false),
        Ex(ExStandExt, "Standing, leaning back", 60, DirectionalWarning + "\nStand with the feet hip-width apart, hands on the small of the back, fingers pointing back.\nLean back gently from the waist as far as is comfortable, knees straight; hold 1–2 seconds and return. 5–10 times.\nStop if pain spreads down the leg or gets worse. Works: back extensors (gentle backward bend).", FigureAnimations.StandingExtension, direction: DirExtension, enabled: false),
        Ex(ExKneeChest, "One knee to the chest", 60, DirectionalWarning + "\nLie on your back with the knees bent. Bring one knee toward the chest with both hands, hold 15–20 seconds, lower slowly and change legs.\nNever pull hard; stop at the first discomfort. Works: stretches the lower back and glutes; hip flexors lift the leg.", FigureAnimations.KneeToChest, direction: DirFlexion, enabled: false),
        Ex(ExStepRaise, "Calf raise on a step", 60, "Stand with the balls of the feet on the edge of a step (or flat on the floor), one hand lightly on a rail.\nRise slowly onto the toes, hold for 1 second, then lower slowly onto the soles.\nKnees straight but soft, trunk upright, belly gently braced; stop if anything hurts.\nWorks: calf muscles (gastrocnemius and soleus).", FigureAnimations.StepRaise, sets: 2, rest: 20),
        Ex(ExToeHeel, "Toe and heel, alternating", 60, "Stand with the feet hip-width apart, one hand lightly on a rail or the desk.\nRise onto the toes of the left foot while the right foot rests on its heel with the toes lifted. Hold a few seconds.\nSwitch sides slowly. Keep the trunk upright and the belly gently braced; stop if anything hurts.\nWorks: calf muscles on one side and the muscles at the front of the shin on the other.", FigureAnimations.ToeHeel, sets: 2, rest: 20),
        Ex(ExKneeDrive, "Knee drive at a banister", 60, "Stand facing a banister or a sturdy desk edge, hands on it taking part of your weight, arms straight.\nLean the trunk slightly forward from the hips (do not lean back), brace the belly.\nLift one knee forward toward hip height, as if hitting a punch bag, lower slowly and switch. Keep the pelvis level and the back still.\nWorks: hip flexors, abdominal muscles (stabilising), glutes of the standing leg, shoulders and arms. Stop if anything hurts.", FigureAnimations.KneeDrive, sets: 2, rest: 20),
        Ex(ExBallPress, "Seated ball press", 60, "Sit tall at the front of the chair, feet flat on the floor, a ball held at chest height.\nBrace the belly, breathe out and push the ball forward until the arms are straight, letting the spine grow tall; ribs down, no leaning back.\nHold 3 seconds, return slowly.\nWorks: deep abdominal muscles, spine stabilisers, chest, shoulders and triceps. Stop if anything hurts.", FigureAnimations.BallPress, sets: 2, rest: 20, direction: DirNeutral),
        Ex(ExLyingBall, "Lying, pressing a ball on the knees", 45, "Lie on your back, knees bent over the hips, a ball resting on the knees.\nBrace the belly. Push the ball away with the middle of the palms, arms straight, and let the spine lengthen along the floor.\nHold a few seconds, breathing normally, then relax.\nWorks: deep abdominal muscles, chest, shoulders and triceps. Stop before any pain.", FigureAnimations.LyingBallPress, sets: 3, rest: 20, direction: DirNeutral),
        Ex(ExPeanutPull, "Knees in and out on a peanut ball", 60, "Lie on your back with the lower legs resting on a peanut ball under the knees, feet off the floor.\nPull the knees toward you, letting the ball roll, then stretch the legs back out. Slow and smooth.\nStay within the range that does not hurt.\nWorks: abdominal muscles and hip flexors; gently mobilises the hips and lower back.", FigureAnimations.PeanutKneePull, sets: 3, rest: 20),
        Ex(ExLegCross, "Ankle over the knee, drawn up on the ball", 45, LegCrossSteps, FigureAnimations.LegCrossPull, sets: 3, rest: 20),
        Ex(ExStrapRaise, "Straight leg raised with a strap", 45, StrapRaiseSteps, FigureAnimations.StrapLegRaise, sets: 3, rest: 20),
        Ex(ExSitStand, "Sit to stand with a ball between the knees", 60, "Sit on the edge of a bed or chair, a ball between the knees.\nStand up, rise onto the toes and stay a moment, lower onto the heels and sit down slowly. Repeat until tired, several sets.\nSqueeze the ball gently, keep the back straight and the belly braced.\nWorks: thighs and glutes, inner thighs (squeezing the ball), calves.", FigureAnimations.SitToStandBall, sets: 3, rest: 30),
        Ex(ExHeelSlide, "Heel slides", 60, "Lie on your back, knees bent, feet flat.\nSlide one heel away along the floor until the leg is straight, keeping the back still and the belly lightly braced, then slide it back. Slow and smooth.\nAlternate legs. Stop before any pain.\nWorks: deep abdominal muscles (keeping the back still), hip and thigh muscles.", FigureAnimations.HeelSlide, sets: 2, rest: 20, direction: DirNeutral),
        Ex(ExClamshell, "Side-lying clamshell", 60, "Lie on your side, knees bent, heels together, a pillow under the head.\nKeeping the feet together and the pelvis still (do not roll backward), lift the top knee and lower it slowly.\nSeveral repetitions, then change side. Stop before any pain.\nWorks: outer hip and glute muscles (gluteus medius).", sets: 2, rest: 20, direction: DirNeutral),
        Ex(ExSidePlankKnees, "Side bridge from the knees", 30, "Lie on your side, knees bent, resting on the forearm with the elbow under the shoulder.\nLift the hips until shoulders, hips and knees form one line; hold 5-10 seconds breathing normally, lower slowly.\nChange side. Stop before any pain; skip if the shoulder complains.\nWorks: side abdominal muscles and the deep back stabilisers (quadratus lumborum), outer hip.", FigureAnimations.SideBridgeKnees, sets: 2, rest: 20, direction: DirNeutral),
        Ex(ExKneeDrop, "Knees to one side", 120, "Lie on your back, knees bent, feet flat.\nLower both knees slowly to one side, only to where it stays comfortable; stop at the first discomfort.\nBring them back and do the other side.", FigureAnimations.KneeDrop, sets: 2),
    ];

    public static List<BreakRule> SuggestedRules() =>
    [
        new BreakRule
        {
            Id = RulePosture, Name = "Change position", Kind = BreakKind.Posture, EveryMinutes = 25, DurationMinutes = 1,
            Display = BreakDisplay.Overlay, Message = "Stand up or change position.", ExerciseIds = [ExStand],
        },
        new BreakRule
        {
            Id = RuleBreak, Name = "Movement break", Kind = BreakKind.Break, EveryMinutes = 50, DurationMinutes = 8,
            Display = BreakDisplay.Overlay, Message = "Step away from the screen.",
            ExerciseIds = [ExWalk, ExLegsUp],
        },
    ];

    /// <summary>Built-in presets; their rules are copies, so applying one never shares objects with it.</summary>
    public static List<BreakPreset> BuiltInPresets() =>
    [
        new BreakPreset
        {
            Id = PresetGentle, Name = "Return to work (frequent)",
            Rules =
            [
                Rule("Change position", BreakKind.Posture, 20, 1, "Stand up or change position.", ExStand),
                Rule("Movement break", BreakKind.Break, 45, 10, "Step away from the screen.", ExWalk, ExLegsUp),
                Rule("Water", BreakKind.Micro, 60, 1, "Drink some water.", BreakDisplay.Card, ExWater),
            ],
        },
        new BreakPreset
        {
            Id = PresetMine, Name = "My program (25 min / hourly session)",
            Rules =
            [
                Rule("Change position", BreakKind.Posture, 25, 1, "Stand up or change position.", ExStand),
                new BreakRule
                {
                    Name = "Exercise session", Kind = BreakKind.Exercise, EveryMinutes = 60, DurationMinutes = 12, AutoDuration = true,
                    Message = "Time for your exercises.", ExerciseIds = [ExHeelBall, ExWallWheel, ExKneeDrive, ExBallPress, ExStepRaise, ExLegsUp],
                },
            ],
        },
        new BreakPreset
        {
            Id = PresetHome, Name = "At home (lying exercises)",
            Rules =
            [
                new BreakRule
                {
                    Name = "Home exercises", Kind = BreakKind.Exercise, EveryMinutes = 120, DurationMinutes = 15, AutoDuration = true,
                    Message = "Time for your exercises.", ExerciseIds = [ExBridge, ExLyingBall, ExPeanutPull, ExLegCross, ExStrapRaise, ExSqueeze, ExSitStand],
                },
            ],
        },
        new BreakPreset { Id = PresetNormal, Name = "Normal", Rules = SuggestedRules() },
        new BreakPreset
        {
            Id = PresetLight, Name = "Light (busy day)",
            Rules =
            [
                Rule("Change position", BreakKind.Posture, 30, 1, "Stand up or change position.", BreakDisplay.Card, ExStand),
                Rule("Movement break", BreakKind.Break, 60, 5, "Step away from the screen.", ExWalk),
            ],
        },
    ];

    /// <summary>Copies the rules of a preset into the settings (new ids, so the preset stays untouched).</summary>
    public static void ApplyPreset(BreakSettings s, BreakPreset preset)
    {
        s.Rules = preset.Rules.Select(Copy).ToList();
    }

    /// <summary>Saves the current rules as a user preset (replacing one with the same name).</summary>
    public static BreakPreset SaveAsPreset(BreakSettings s, string name)
    {
        name = string.IsNullOrWhiteSpace(name) ? "My preset" : name.Trim();
        s.Presets.RemoveAll(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        var preset = new BreakPreset { Name = name, Rules = s.Rules.Select(Copy).ToList() };
        s.Presets.Add(preset);
        return preset;
    }

    public static BreakRule Copy(BreakRule r) => new()
    {
        Name = r.Name, Kind = r.Kind, Enabled = r.Enabled, EveryMinutes = r.EveryMinutes, DurationMinutes = r.DurationMinutes,
        Display = r.Display, ExerciseIds = [.. r.ExerciseIds], Message = r.Message, AutoDuration = r.AutoDuration, CloseApps = r.CloseApps,
    };

    /// <summary>Repairs loaded settings and adds the suggestions once.</summary>
    public static void Normalize(BreakSettings s)
    {
        s.Rules ??= [];
        s.Exercises ??= [];
        s.Presets ??= [];
        s.WorkDays ??= [];
        s.PostponeOptions ??= [];
        s.ExcludedMonitors ??= [];
        s.CallApps ??= [];
        s.IgnoredMicApps ??= [];
        s.WorkFrom = string.IsNullOrWhiteSpace(s.WorkFrom) ? "09:00" : s.WorkFrom.Trim();
        s.WorkTo = string.IsNullOrWhiteSpace(s.WorkTo) ? "17:30" : s.WorkTo.Trim();

        s.Calendar ??= new CalendarSettings();
        s.QuietPeriods ??= [];
        s.PauseApps ??= [];
        if (s.SeedVersion < 1)
        {
            var have = s.Exercises.Select(e => e.Id).ToHashSet();
            s.Exercises.AddRange(SuggestedExercises().Where(e => !have.Contains(e.Id)));
            if (s.Rules.Count == 0) s.Rules.AddRange(SuggestedRules());
        }
        if (s.SeedVersion < 2)
        {
            // Added in 2.27: animations, sets, more exercises, and Teams as the app to close.
            var suggested = SuggestedExercises();
            foreach (var sug in suggested)
            {
                var mine = s.Exercises.FirstOrDefault(e => e.Id == sug.Id);
                if (mine is null)
                {
                    if (s.SeedVersion >= 1) s.Exercises.Add(sug);
                }
                else if (string.IsNullOrEmpty(mine.Animation) && mine.Sets <= 1)
                {
                    mine.Animation = sug.Animation;
                    mine.Sets = sug.Sets;
                    mine.RestSeconds = sug.RestSeconds;
                }
            }
            if (s.PauseApps.Count == 0) s.PauseApps.Add(new PauseApp { ProcessName = "ms-teams", Restart = "ms-teams:" });
        }
        if (s.SeedVersion < 5)
        {
            // 2.30: the pelvic lift steps now say to keep the belly and back braced (only when still unedited).
            var bridge = s.Exercises.FirstOrDefault(e => e.Id == ExBridge);
            if (bridge is not null && bridge.Steps == BridgeStepsV1) bridge.Steps = BridgeSteps;
        }
        if (s.SeedVersion < 6)
        {
            // 2.32: steps of two home exercises now match how they are really done (only when still unedited).
            var strap = s.Exercises.FirstOrDefault(e => e.Id == ExStrapRaise);
            if (strap is not null && BreakTranslations.Localize(strap.Steps, "en") == StrapRaiseStepsV1) strap.Steps = StrapRaiseSteps;
            var cross = s.Exercises.FirstOrDefault(e => e.Id == ExLegCross);
            if (cross is not null && BreakTranslations.Localize(cross.Steps, "en") == LegCrossStepsV1) cross.Steps = LegCrossSteps;
        }
        if (s.SeedVersion < 6)
        {
            // Added in 2.28-2.32: more exercises (the ones that bend the spine one way ship switched off).
            var have = s.Exercises.Select(e => e.Id).ToHashSet();
            s.Exercises.AddRange(SuggestedExercises().Where(e => !have.Contains(e.Id)));
        }
        if (s.SeedVersion < 7)
        {
            // 2.33: animations for heel slides and the side bridge (only where none was chosen).
            foreach (var (id, anim) in new[] { (ExHeelSlide, FigureAnimations.HeelSlide), (ExSidePlankKnees, FigureAnimations.SideBridgeKnees) })
            {
                var ex = s.Exercises.FirstOrDefault(e => e.Id == id);
                if (ex is not null && string.IsNullOrEmpty(ex.Animation)) ex.Animation = anim;
            }
        }
        if (s.SeedVersion < 8)
        {
            // 2.34: every built-in exercise gets its animation (older settings were created before the animations existed).
            foreach (var sug in SuggestedExercises().Where(e => !string.IsNullOrEmpty(e.Animation)))
            {
                var ex = s.Exercises.FirstOrDefault(e => e.Id == sug.Id);
                if (ex is not null && string.IsNullOrEmpty(ex.Animation)) ex.Animation = sug.Animation;
            }
            // And a sensible default selection for the two basic reminders (their 1 and 8 minutes hold only a few exercises).
            foreach (var r in s.Rules.Where(r => r.Kind is BreakKind.Posture or BreakKind.Break))
            {
                if (r.Kind == BreakKind.Posture && r.DurationMinutes <= 2) r.ExerciseIds = [ExStand];
                else if (r.Kind == BreakKind.Break && r.DurationMinutes is >= 5 and <= 12) r.ExerciseIds = [ExWalk, ExHinge, ExToeHeel, ExWallWheel];
            }
        }
        if (s.SeedVersion < 9)
        {
            // 2.35: the last built-in exercises got animations too.
            foreach (var sug in SuggestedExercises().Where(e => !string.IsNullOrEmpty(e.Animation)))
            {
                var ex = s.Exercises.FirstOrDefault(e => e.Id == sug.Id);
                if (ex is not null && string.IsNullOrEmpty(ex.Animation)) ex.Animation = sug.Animation;
            }
        }
        if (s.SeedVersion < 10)
        {
            // 2.37.2: the exercise editor's animation picker could clear the stored animation when the page opened; restore them.
            foreach (var sug in SuggestedExercises().Where(e => !string.IsNullOrEmpty(e.Animation)))
            {
                var ex = s.Exercises.FirstOrDefault(e => e.Id == sug.Id);
                if (ex is not null && string.IsNullOrEmpty(ex.Animation)) ex.Animation = sug.Animation;
            }
        }
        s.SeedVersion = CurrentSeed;
        s.Language = BreakText.Normalize(s.Language);

        var seen = new HashSet<string>();
        foreach (var e in s.Exercises)
        {
            if (string.IsNullOrWhiteSpace(e.Id) || !seen.Add(e.Id)) { e.Id = NewId.Short(); seen.Add(e.Id); }
            e.Name ??= string.Empty;
            e.Steps ??= string.Empty;
            e.Animation = FigureAnimations.Find(e.Animation)?.Id ?? string.Empty;
            e.Direction = e.Direction is DirNeutral or DirExtension or DirFlexion ? e.Direction : string.Empty;
            e.Sets = Math.Clamp(e.Sets, 1, 10);
            e.RestSeconds = Math.Clamp(e.RestSeconds, 0, 300);
            e.DurationSeconds = Math.Clamp(e.DurationSeconds, 10, Math.Clamp(s.MaxSetMinutes, 1, 60) * 60);
        }
        var exerciseIds = seen.ToHashSet();
        seen.Clear();
        foreach (var r in s.Rules) NormalizeRule(r, seen, exerciseIds);
        foreach (var p in s.Presets)
        {
            if (string.IsNullOrWhiteSpace(p.Id)) p.Id = NewId.Short();
            p.Name ??= string.Empty;
            p.Rules ??= [];
            var pseen = new HashSet<string>();
            foreach (var r in p.Rules) NormalizeRule(r, pseen, exerciseIds);
        }

        s.WorkDays = s.WorkDays.Where(d => d is >= 1 and <= 7).Distinct().Order().ToList();
        s.PostponeOptions = s.PostponeOptions.Where(m => m is >= 1 and <= 120).Distinct().Order().Take(4).ToList();
        if (s.PostponeOptions.Count == 0) s.PostponeOptions = [5, 10, 15];
        s.NoticeMinutes = Math.Clamp(s.NoticeMinutes, 0, 30);
        s.MergeMinutes = Math.Clamp(s.MergeMinutes, 0, 30);
        s.MaxSetMinutes = Math.Clamp(s.MaxSetMinutes, 1, 60);
        s.Calendar.BufferBeforeMinutes = Math.Clamp(s.Calendar.BufferBeforeMinutes, 0, 60);
        var qseen = new HashSet<string>();
        foreach (var q in s.QuietPeriods)
        {
            if (string.IsNullOrWhiteSpace(q.Id) || !qseen.Add(q.Id)) { q.Id = NewId.Short(); qseen.Add(q.Id); }
            q.Name ??= string.Empty;
            q.From = string.IsNullOrWhiteSpace(q.From) ? "12:30" : q.From.Trim();
            q.To = string.IsNullOrWhiteSpace(q.To) ? "13:30" : q.To.Trim();
            q.Days = (q.Days ?? []).Where(d => d is >= 1 and <= 7).Distinct().Order().ToList();
        }
        s.PauseApps.RemoveAll(a => string.IsNullOrWhiteSpace(a.ProcessName));
        foreach (var a in s.PauseApps)
        {
            if (string.IsNullOrWhiteSpace(a.Id)) a.Id = NewId.Short();
            a.ProcessName = CleanNames([a.ProcessName]).FirstOrDefault() ?? string.Empty;
            a.Restart = a.Restart?.Trim() ?? string.Empty;
        }
        s.PostponeCapMinutes = Math.Clamp(s.PostponeCapMinutes, 0, BreakSettings.MaxPostponeCap);
        s.OverlayOpacity = Math.Clamp(double.IsFinite(s.OverlayOpacity) ? s.OverlayOpacity : 0.82, 0.5, 0.95);
        s.AfterCallMinutes = Math.Clamp(s.AfterCallMinutes, 0, 30);
        s.CallGraceSeconds = Math.Clamp(s.CallGraceSeconds, 0, 300);
        s.Rehab ??= new RehabSettings();
        s.Rehab.SyncMinutes = Math.Clamp(s.Rehab.SyncMinutes, 5, 1440);
        if (string.IsNullOrWhiteSpace(s.Rehab.DeviceName)) s.Rehab.DeviceName = "laptop";
        s.Rehab.CheckinRepeatMinutes = Math.Clamp(s.Rehab.CheckinRepeatMinutes, 1, 120);
        if (!TimeSpan.TryParse(s.Rehab.MorningTime, System.Globalization.CultureInfo.InvariantCulture, out _)) s.Rehab.MorningTime = "09:00";
        if (!TimeSpan.TryParse(s.Rehab.EveningTime, System.Globalization.CultureInfo.InvariantCulture, out _)) s.Rehab.EveningTime = "21:00";
        s.SkipHoldSeconds = Math.Clamp(s.SkipHoldSeconds, 1, 30);
        s.SkipsPerDay = Math.Clamp(s.SkipsPerDay, 0, 20);
        s.SkipRetryMinutes = Math.Clamp(s.SkipRetryMinutes, 1, 240);
        s.CallApps = CleanNames(s.CallApps);
        s.IgnoredMicApps = CleanNames(s.IgnoredMicApps);
        s.ExcludedMonitors = s.ExcludedMonitors.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        BreakTranslations.Apply(s);
    }

    private static void NormalizeRule(BreakRule r, HashSet<string> seen, HashSet<string> exerciseIds)
    {
        if (string.IsNullOrWhiteSpace(r.Id) || !seen.Add(r.Id)) { r.Id = NewId.Short(); seen.Add(r.Id); }
        r.Name ??= string.Empty;
        r.Message ??= string.Empty;
        r.ExerciseIds = (r.ExerciseIds ?? []).Where(exerciseIds.Contains).ToList();
        r.EveryMinutes = Math.Clamp(r.EveryMinutes, 5, 480);
        r.DurationMinutes = Math.Clamp(r.DurationMinutes, 1, 60);
        if (!Enum.IsDefined(r.Kind)) r.Kind = BreakKind.Break;
        if (!Enum.IsDefined(r.Display)) r.Display = BreakDisplay.Overlay;
    }

    /// <summary>"ms-teams.exe" → "ms-teams"; trims, drops empties and duplicates.</summary>
    public static List<string> CleanNames(IEnumerable<string> names) => names
        .Select(n => n?.Trim() ?? string.Empty)
        .Select(n => n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n[..^4] : n)
        .Where(n => n.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    public static string KindLabel(BreakKind kind) => kind switch
    {
        BreakKind.Posture => "Change of position",
        BreakKind.Exercise => "Exercises",
        BreakKind.Micro => "Short reminder",
        _ => "Break",
    };

    private static BreakExercise Ex(string id, string name, int seconds, string steps, string animation = "", int sets = 1, int rest = 30, string direction = "", bool enabled = true) =>
        new() { Id = id, Name = name, DurationSeconds = seconds, Steps = steps, Suggested = true, Animation = animation, Sets = sets, RestSeconds = rest, Direction = direction, Enabled = enabled };

    private static BreakRule Rule(string name, BreakKind kind, int every, int duration, string message, params string[] exercises) =>
        Rule(name, kind, every, duration, message, BreakDisplay.Overlay, exercises);

    private static BreakRule Rule(string name, BreakKind kind, int every, int duration, string message, BreakDisplay display, params string[] exercises) =>
        new() { Name = name, Kind = kind, EveryMinutes = every, DurationMinutes = duration, Message = message, Display = display, ExerciseIds = [.. exercises] };
}
