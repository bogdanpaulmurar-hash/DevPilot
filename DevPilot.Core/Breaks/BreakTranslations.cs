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
        (BreakCatalog.StrapRaiseStepsV1, "Întinde-te pe spate cu un picior îndoit, gamba pe minge. Pune o sfoară în jurul labei celuilalt picior, care rămâne complet întins.\nTrage piciorul întins în sus cu mâinile cât merge fără durere, apoi coboară-l lent.\nMai multe serii, apoi schimbă piciorul.\nLucrează: întinde spatele coapsei și gamba (ischiogambieri, gambă); abdominalii țin spatele nemișcat."),
        (BreakCatalog.LegCrossStepsV1, "Întinde-te pe spate cu un picior sprijinit pe minge. Pune glezna celuilalt picior peste genunchiul piciorului de pe minge.\nCu piciorul de pe minge trage piciorul încrucișat în sus (în sus, nu spre piept) până simți o întindere în fesier.\nRămâi în intervalul în care nu doare; mai multe serii, apoi schimbă piciorul.\nLucrează: întinde mușchii profunzi ai fesei (piriform) și rotatorii șoldului."),
        ("Pelvic lift", "Ridicarea bazinului"),
        (BreakCatalog.BridgeStepsV1,
         "Întinde-te pe spate, genunchii îndoiți, tălpile pe podea.\nRidică bazinul lent, ține, coboară lent.\nOprește-te înainte de orice durere."),
        (BreakCatalog.BridgeSteps,
         "Întinde-te pe spate, genunchii îndoiți, tălpile pe podea.\nPăstrează abdomenul și spatele încordate, ridică bazinul în sus și ține cât e confortabil.\nCoboară lent și repetă câteva serii.\nLucrează: fesierii, ischiogambierii și extensorii spatelui, cu abdominalii care stabilizează. Oprește-te înainte de orice durere."),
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
        ("At home (lying exercises)", "Acasă (exerciții întins)"),
        ("Home exercises", "Exerciții acasă"),
    ];

    private const string WarnRo = "Doar dacă kinetoterapeutul a constatat că această direcție de mișcare îți ameliorează simptomele; altfel lasă exercițiul dezactivat.";

    // Exercises added in 2.28: matched by id against the English text of the catalog.
    private static readonly Dictionary<string, (string Name, string Steps)> ByExercise = new()
    {
        [BreakCatalog.ExBirdDog] = ("Patrupedie: braț și picior opuse",
            "În patru labe, mâinile sub umeri, genunchii sub șolduri, spatele drept, gâtul lung.\nÎntărește ușor abdomenul, apoi glisează un braț înainte și piciorul opus înapoi până ajung în linie cu spatele; nu lăsa șoldurile să se rotească și zona lombară să cadă.\nȚine 3 secunde, revino încet și schimbă partea.\nLucrează: mușchii abdominali profunzi, fesierii, extensorii spatelui, stabilizatorii umărului. Oprește-te la primul disconfort."),
        [BreakCatalog.ExDeadBug] = ("Gândacul întors (dead bug)",
            "Întinde-te pe spate, brațele în sus deasupra umerilor, șoldurile și genunchii îndoiți la 90°, abdomenul ușor încordat ca zona lombară să rămână nemișcată pe podea.\nCoboară lent un braț peste cap și piciorul opus întins, fără să arcuiești spatele.\nRevino și schimbă partea.\nLucrează: abdominalii profunzi (transvers), flexorii șoldului controlați. Oprește-te la primul disconfort."),
        [BreakCatalog.ExHinge] = ("Aplecare din șold la perete",
            "Stai cu spatele la perete, la o palmă distanță, picioarele la lățimea șoldurilor, genunchii ușor îndoiți.\nDu șoldurile drept în spate până ating peretele; spatele rămâne drept, pieptul se apleacă din șolduri.\nÎmpinge în tălpi ca să te ridici, strângând fesierii.\nLucrează: fesierii și ischiogambierii; exersează aplecarea fără rotunjirea zonei lombare."),
        [BreakCatalog.ExBrace] = ("Încordarea abdominală ușoară",
            "Stai drept pe scaun sau întins pe spate cu genunchii îndoiți.\nExpiră și trage ușor abdomenul spre interior, ca și cum ai strânge o curea cu o gaură; nu ține respirația.\nȚine 5–10 secunde respirând normal, apoi relaxează. Repetă.\nLucrează: abdominalii profunzi (transvers) și planșeul pelvin."),
        [BreakCatalog.ExGlutes] = ("Strângerea fesierilor",
            "Stai în picioare sau întins pe spate.\nStrânge fesierii 5 secunde; spatele rămâne nemișcat, fără arcuire.\nRelaxează lent. Repetă.\nLucrează: mușchiul fesier mare."),
        [BreakCatalog.ExStepRaise] = ("Ridicări pe vârfuri pe treaptă",
            "Stai cu perna labei pe marginea unei trepte (sau pe podea), o mână ușor pe balustradă.\nUrcă lent pe vârfuri, ține 1 secundă, apoi coboară lent pe tălpi.\nGenunchii drepți dar relaxați, trunchiul vertical, abdomenul ușor încordat; oprește-te dacă doare.\nLucrează: mușchii gambei (gemenii și solearul)."),
        [BreakCatalog.ExToeHeel] = ("Vârf și călcâi, alternativ",
            "Stai cu picioarele la lățimea șoldurilor, o mână ușor pe balustradă sau pe birou.\nUrcă pe vârful piciorului stâng, iar dreptul se sprijină pe călcâi cu degetele ridicate. Ține câteva secunde.\nSchimbă lent partea. Trunchiul vertical, abdomenul ușor încordat; oprește-te dacă doare.\nLucrează: gamba pe o parte și mușchii din fața gambei pe cealaltă."),
        [BreakCatalog.ExKneeDrive] = ("Genunchi ridicat la balustradă",
            "Stai cu fața la o balustradă sau la marginea unui birou stabil, mâinile pe ea preluând o parte din greutate, brațele întinse.\nÎnclină trunchiul ușor înainte din șolduri (nu te înclina spre spate), încordează abdomenul.\nRidică un genunchi înainte spre înălțimea șoldului, ca și cum ai lovi un sac de box, coboară lent și schimbă. Bazinul drept, spatele nemișcat.\nLucrează: flexorii șoldului, abdominalii (stabilizare), fesierii piciorului de sprijin, umerii și brațele. Oprește-te dacă doare."),
        [BreakCatalog.ExBallPress] = ("Împingerea mingii din șezut",
            "Stai drept pe marginea scaunului, tălpile pe podea, o minge la nivelul pieptului.\nÎncordează abdomenul, expiră și împinge mingea înainte până se întind brațele, lăsând coloana să crească în înălțime; coastele în jos, fără aplecare spre spate.\nȚine 3 secunde, revino lent.\nLucrează: abdominalii profunzi, stabilizatorii coloanei, pieptul, umerii și tricepsul. Oprește-te dacă doare."),
        [BreakCatalog.ExLyingBall] = ("Întins, împingând o minge pe genunchi",
            "Întinde-te pe spate, genunchii îndoiți deasupra șoldurilor, o minge sprijinită pe genunchi.\nÎncordează abdomenul. Împinge mingea cu mijlocul palmelor, brațele întinse, și lasă coloana să se lungească pe podea.\nȚine câteva secunde, respirând normal, apoi relaxează.\nLucrează: abdominalii profunzi, pieptul, umerii și tricepsul. Oprește-te înainte de orice durere."),
        [BreakCatalog.ExPeanutPull] = ("Genunchi spre tine și înapoi pe mingea peanut",
            "Întinde-te pe spate cu gambele sprijinite pe o minge peanut sub genunchi, tălpile ridicate de pe podea.\nAdu genunchii spre tine, lăsând mingea să ruleze, apoi întinde picioarele înapoi. Lent și fluid.\nRămâi în intervalul în care nu doare.\nLucrează: abdominalii și flexorii șoldului; mobilizează ușor șoldurile și zona lombară."),
        [BreakCatalog.ExLegCross] = ("Glezna peste genunchi, trasă în sus pe minge",
            "Întinde-te pe spate cu un picior sprijinit pe minge. Pune glezna celuilalt picior peste genunchiul piciorului de pe minge (o sfoară în jurul labei încrucișate ajută).\nRulează mingea încet cu piciorul care se sprijină pe ea, trăgând piciorul încrucișat în sus (în sus, nu spre piept) până simți o întindere în fesier. Lent și controlat.\nRămâi în intervalul în care nu doare; mai multe serii, apoi schimbă piciorul.\nLucrează: întinde mușchii profunzi ai fesei (piriform) și rotatorii șoldului."),
        [BreakCatalog.ExStrapRaise] = ("Piciorul întins ridicat cu o sfoară",
            "Întinde-te pe spate, ambele gambe sprijinite pe minge, picioarele întinse. Pune o sfoară în jurul labei unui picior.\nTrage piciorul întins în sus cu sfoara, cu ajutorul brațelor, ca mușchii piciorului să rămână relaxați; genunchiul rămâne întins. Mergi doar cât nu doare, ține scurt, coboară lent.\n2 serii pe picior; celălalt picior se odihnește pe minge.\nLucrează: întinde spatele coapsei și gamba (ischiogambieri, gambă); abdominalii țin spatele nemișcat."),
        [BreakCatalog.ExHeelSlide] = ("Alunecarea călcâiului",
            "Întinde-te pe spate, genunchii îndoiți, tălpile pe podea.\nAlunecă un călcâi pe podea până se întinde piciorul, ținând spatele nemișcat și abdomenul ușor încordat, apoi adu-l înapoi. Lent și fluid.\nAlternează picioarele. Oprește-te înainte de orice durere.\nLucrează: abdominalii profunzi (țin spatele nemișcat), mușchii șoldului și coapsei."),
        [BreakCatalog.ExClamshell] = ("Scoica, pe o parte",
            "Întinde-te pe o parte, genunchii îndoiți, tălpile lipite, o pernă sub cap.\nCu tălpile lipite și bazinul nemișcat (nu te rostogoli spre spate), ridică genunchiul de sus și coboară-l lent.\nMai multe repetări, apoi schimbă partea. Oprește-te înainte de orice durere.\nLucrează: mușchii laterali ai șoldului și fesierii (fesier mijlociu)."),
        [BreakCatalog.ExSidePlankKnees] = ("Punte laterală din genunchi",
            "Întinde-te pe o parte, genunchii îndoiți, sprijinit pe antebraț cu cotul sub umăr.\nRidică șoldurile până când umărul, șoldul și genunchii formează o linie; ține 5–10 secunde respirând normal, coboară lent.\nSchimbă partea. Oprește-te înainte de orice durere; sari peste dacă umărul deranjează.\nLucrează: abdominalii laterali și stabilizatorii profunzi ai spatelui (pătratul lombar), șoldul lateral."),
        [BreakCatalog.ExSitStand] = ("Din șezut în picioare, cu minge între genunchi",
            "Stai pe marginea patului sau a scaunului, o minge între genunchi.\nRidică-te în picioare, urcă pe vârfuri și stai puțin, coboară pe călcâie și așază-te lent. Repetă până obosești, mai multe serii.\nStrânge ușor mingea, spatele drept, abdomenul încordat.\nLucrează: coapsele și fesierii, interiorul coapselor (strângerea mingii), gambele."),
        [BreakCatalog.ExProne] = ("Pe burtă, sprijinit pe coate",
            WarnRo + "\nÎntinde-te pe burtă, apoi ridică-te încet pe antebrațe, coatele sub umeri, șoldurile rămân pe podea, spatele relaxat.\nRămâi 10–20 de secunde, coboară lent. Repetă de câteva ori.\nOprește-te dacă durerea se extinde pe picior sau se agravează. Lucrează: extensorii spatelui; întinde peretele abdominal."),
        [BreakCatalog.ExStandExt] = ("În picioare, aplecare spre spate",
            WarnRo + "\nStai cu picioarele la lățimea șoldurilor, mâinile în zona lombară, degetele spre spate.\nÎnclină-te ușor spre spate din talie cât e confortabil, genunchii drepți; ține 1–2 secunde și revino. De 5–10 ori.\nOprește-te dacă durerea se extinde pe picior sau se agravează. Lucrează: extensorii spatelui (aplecare ușoară spre spate)."),
        [BreakCatalog.ExKneeChest] = ("Un genunchi la piept",
            WarnRo + "\nÎntinde-te pe spate cu genunchii îndoiți. Adu un genunchi spre piept cu ambele mâini, ține 15–20 de secunde, coboară lent și schimbă piciorul.\nNu trage cu forță; oprește-te la primul disconfort. Lucrează: întinde zona lombară și fesierii; flexorii șoldului ridică piciorul."),
    };

    /// <summary>The built-in text in the wanted language, or the text unchanged when it is not a built-in one.</summary>
    public static string Localize(string text, string language)
    {
        if (string.IsNullOrEmpty(text)) return text;
        bool ro = BreakText.Normalize(language) == BreakText.Romanian;
        foreach (var (en, roText) in Phrases)
            if (text == en || text == roText) return ro ? roText : en;
        foreach (var ex in BreakCatalog.SuggestedExercises())
        {
            if (!ByExercise.TryGetValue(ex.Id, out var r)) continue;
            if (text == ex.Name || text == r.Name) return ro ? r.Name : ex.Name;
            if (text == ex.Steps || text == r.Steps) return ro ? r.Steps : ex.Steps;
        }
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
