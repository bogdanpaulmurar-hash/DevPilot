using DevPilot.Models;

namespace DevPilot.Core.Breaks;

/// <summary>
/// Romanian versions of the built-in texts (exercises, rules, presets). Only text that still equals a built-in default
/// is switched when the break language changes; anything the user edited stays as written.
/// </summary>
public static class BreakTranslations
{
    private static readonly (string En, string Ro)[] Phrases =
    [
        ("Walk", "Plimbare"),
        ("Stand up slowly, using the desk if needed.\nWalk at an easy pace (corridor, to the window, get water).\nKeep your back upright, look ahead, relax the shoulders.",
         "Ridică-te încet, sprijinindu-te de birou dacă e nevoie.\nMergi în ritm lejer (pe coridor, la fereastră, după apă).\nPăstrează spatele drept, privește înainte, relaxează umerii."),
        ("Stand and reset posture", "Ridică-te și corectează postura"),
        ("Stand with feet hip-width apart, weight on both feet.\nLet the shoulders drop back and down; chin slightly in.\nBreathe calmly and shift your weight gently from one foot to the other.",
         "Stai în picioare, tălpile la lățimea șoldurilor, greutatea pe ambele picioare.\nLasă umerii în spate și în jos; bărbia ușor retrasă.\nRespiră calm și mută ușor greutatea de pe un picior pe altul."),
        ("Lie on your back, legs raised", "Întins pe spate, picioarele ridicate"),
        ("Lie on your back on a mat or bed.\nRest the lower legs on a chair or cushions, knees and hips bent about 90°.\nArms by your side, breathe slowly. Get up by rolling onto your side first.",
         "Întinde-te pe spate pe saltea sau pat.\nSprijină gambele pe un scaun sau pe perne, genunchii și șoldurile îndoite la circa 90°.\nBrațele pe lângă corp, respiră lent. Ridică-te întâi rostogolindu-te pe o parte."),
        ("Calm breathing", "Respirație calmă"),
        ("Sit or stand upright.\nBreathe in through the nose for 4 seconds, letting the belly expand.\nBreathe out slowly for 6 seconds. Repeat.",
         "Stai drept, așezat sau în picioare.\nInspiră pe nas 4 secunde, lăsând abdomenul să se umfle.\nExpiră lent 6 secunde. Repetă."),
        ("Shoulder rolls and neck release", "Rotiri de umeri și relaxarea gâtului"),
        ("Roll both shoulders slowly backwards 10 times.\nTurn the head gently left and right, without forcing.\nKeep the lower back still.",
         "Rotește ambii umeri lent spre spate de 10 ori.\nÎntoarce capul ușor la stânga și la dreapta, fără să forțezi.\nȚine zona lombară nemișcată."),
        ("Calf raises at the desk", "Ridicări pe vârfuri la birou"),
        ("Stand and hold the desk lightly.\nRise slowly onto your toes, then lower. 10–15 times.\nKeep the back straight; do not lean forward.",
         "Stai în picioare, sprijinit ușor de birou.\nUrcă lent pe vârfuri, apoi coboară. De 10–15 ori.\nPăstrează spatele drept; nu te apleca în față."),
        ("Drink water", "Bea apă"),
        ("Drink a glass of water.\nRefill the bottle for the next hour.", "Bea un pahar cu apă.\nUmple sticla pentru ora următoare."),
        ("Rest your eyes", "Odihnește ochii"),
        ("Look at something at least 6 m away for 20–30 seconds.\nBlink slowly a few times.",
         "Privește ceva aflat la cel puțin 6 m, 20–30 de secunde.\nClipește lent de câteva ori."),
        ("Seated heel raise with a ball", "Ridicări pe vârfuri așezat, cu minge"),
        ("Sit tall on the chair, a small ball between your knees.\nRise onto your toes and hold for 3 seconds.\nLower slowly. Keep breathing.",
         "Stai drept pe scaun, cu o minge mică între genunchi.\nUrcă pe vârfuri și ține 3 secunde.\nCoboară lent. Continuă să respiri."),
        ("Wall wheel reach", "Rulare cu roata pe perete"),
        ("Stand facing the wall, hands on the wheel at shoulder height.\nRoll the wheel slowly up the wall, only as far as it stays comfortable.\nRoll it back down. Do not arch the lower back.",
         "Stai cu fața la perete, mâinile pe roată la înălțimea umerilor.\nRulează roata lent în sus pe perete, doar cât rămâne confortabil.\nRulează înapoi în jos. Nu arcui zona lombară."),
        ("Pelvic lift", "Ridicarea bazinului"),
        ("Lie on your back, knees bent, feet flat on the floor.\nLift the pelvis slowly, hold, lower slowly.\nStop before any pain.",
         "Întinde-te pe spate, genunchii îndoiți, tălpile pe podea.\nRidică bazinul lent, ține, coboară lent.\nOprește-te înainte de orice durere."),
        ("Knee squeeze with a ball", "Strângerea mingii între genunchi"),
        ("Lie on your back, knees bent, a ball between the knees.\nSqueeze gently, hold for 5 seconds, release.\nBreathe normally.",
         "Întinde-te pe spate, genunchii îndoiți, o minge între genunchi.\nStrânge ușor, ține 5 secunde, relaxează.\nRespiră normal."),
        ("Knees to one side", "Genunchii într-o parte"),
        ("Lie on your back, knees bent, feet flat.\nLower both knees slowly to one side, only to where it stays comfortable; stop at the first discomfort.\nBring them back and do the other side.",
         "Întinde-te pe spate, genunchii îndoiți, tălpile pe podea.\nCoboară ambii genunchi lent într-o parte, doar cât rămâne confortabil; oprește-te la primul disconfort.\nRevino și fă și cealaltă parte."),
        // rules and presets
        ("Change position", "Schimbă poziția"),
        ("Stand up or change position.", "Ridică-te sau schimbă poziția."),
        ("Movement break", "Pauză de mișcare"),
        ("Step away from the screen.", "Depărtează-te de ecran."),
        ("Water", "Apă"),
        ("Drink some water.", "Bea puțină apă."),
        ("Exercise session", "Sesiune de exerciții"),
        ("Time for your exercises.", "E timpul pentru exerciții."),
        ("Return to work (frequent)", "Reluarea lucrului (frecvent)"),
        ("My program (25 min / hourly session)", "Programul meu (25 min / sesiune din oră în oră)"),
        ("Normal", "Normal"),
        ("Light (busy day)", "Ușor (zi aglomerată)"),
    ];

    /// <summary>The built-in text in the wanted language, or the text unchanged when it is not a built-in one.</summary>
    public static string Localize(string text, string language)
    {
        if (string.IsNullOrEmpty(text)) return text;
        bool ro = BreakText.Normalize(language) == BreakText.Romanian;
        foreach (var (en, roText) in Phrases)
            if (text == en || text == roText) return ro ? roText : en;
        return text;
    }

    /// <summary>Switches every built-in text of the settings (exercises, rules, presets) to the break language.</summary>
    public static void Apply(BreakSettings s)
    {
        string lang = BreakText.Normalize(s.Language);
        s.Language = lang;
        foreach (var e in s.Exercises)
        {
            e.Name = Localize(e.Name, lang);
            e.Steps = Localize(e.Steps, lang);
        }
        foreach (var r in s.Rules) Rule(r, lang);
        foreach (var p in s.Presets)
        {
            p.Name = Localize(p.Name, lang);
            foreach (var r in p.Rules) Rule(r, lang);
        }
    }

    private static void Rule(BreakRule r, string lang)
    {
        r.Name = Localize(r.Name, lang);
        r.Message = Localize(r.Message, lang);
    }
}
