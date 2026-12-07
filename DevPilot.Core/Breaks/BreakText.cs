namespace DevPilot.Core.Breaks;

/// <summary>
/// Everything the break screens say (notice card, overlay, notifications, tray status), in the language chosen for
/// breaks. This is independent of any other language setting of the app.
/// </summary>
public static class BreakText
{
    public const string English = "en";
    public const string Romanian = "ro";

    public static readonly IReadOnlyList<(string Code, string Name)> Languages = [(English, "English"), (Romanian, "Română")];

    public static string Normalize(string? code) =>
        string.Equals(code?.Trim(), Romanian, StringComparison.OrdinalIgnoreCase) ? Romanian : English;

    /// <summary>The text for <paramref name="key"/>; <c>{0}</c>, <c>{1}</c> are filled from <paramref name="args"/>. Unknown keys return the key.</summary>
    public static string Get(string? language, string key, params object[] args)
    {
        var table = Normalize(language) == Romanian ? Ro : En;
        if (!table.TryGetValue(key, out var text) && !En.TryGetValue(key, out text)) return key;
        return args.Length == 0 ? text : string.Format(text, args);
    }

    private static readonly Dictionary<string, string> En = new()
    {
        ["off"] = "Off",
        ["pausedUntil"] = "Paused until {0}",
        ["outsideHours"] = "Outside working hours ({0}–{1})",
        ["left"] = "{0}: {1} left",
        ["waitsForCall"] = "{0} waits until the call ends",
        ["waitsForMeeting"] = "{0} waits until the meeting ends",
        ["dueIn"] = "{0} in {1}",
        ["testOutside"] = "Test only works inside work time and when reminders are on.",
        ["testBusy"] = "Another reminder is on screen; finish it first.",
        ["next"] = "Next: {0} in {1}",
        ["starting"] = "Starting…",
        ["noRule"] = "No reminder is turned on",
        ["callsOff"] = "Call detection is off.",
        ["inCall"] = "In a call now: {0}",
        ["noCall"] = "No call right now.",
        ["addRuleFirst"] = "Add a reminder on the Breaks page first.",
        ["breaks"] = "Breaks",
        ["done"] = "Done",
        ["startNow"] = "Start now",
        ["plusMin"] = "+{0} min",
        ["nextExercise"] = "Next exercise",
        ["endBreak"] = "End break",
        ["holdToSkip"] = "Hold to skip",
        ["holdToSkipLeft"] = "Hold to skip · {0} left today",
        ["holdToSkipTyped"] = "Hold to skip (then type “skip”)",
        ["typeSkip"] = "Type “skip” to end this break:",
        ["breakSkipped"] = "Break skipped",
        ["comesBack"] = "{0} comes back in {1} min.",
        ["nextStep"] = "Next: {0}",
        ["isDue"] = "{0} is due",
        ["kindLine"] = "{0} of {1} min",
        ["hintCall"] = "You are in a call: the break waits until it ends, postponing is not limited.",
        ["hintMeeting"] = "You have a meeting: the break waits until it ends, postponing is not limited.",
        ["hintCallEnded"] = "Your call ended. The break starts soon.",
        ["hintMax"] = "Postponed the maximum time; the break starts when the time is up.",
        ["hintLeft"] = "You can still postpone {0} min.",
        ["kindPosture"] = "Change of position",
        ["kindBreak"] = "Break",
        ["kindExercise"] = "Exercises",
        ["kindMicro"] = "Short reminder",
        ["set"] = "Set {0} of {1}",
        ["rest"] = "Rest",
        ["restNext"] = "Rest. Next: set {0} of {1}.",
        ["restFree"] = "Stay away from the screen. Walk, stand, or rest lying down.",
        ["reopenApps"] = "Reopening {0}",
        ["disclaimer"] = "General suggestions, not medical advice. Check them with your physiotherapist or doctor, and stop any movement at the first discomfort.",
        ["painTitle"] = "How does your back feel now?",
        ["painHint"] = "0 = no pain, 10 = the worst. One tap, kept only on this PC; it never changes when a break comes.",
        ["painSaved"] = "Saved: {0}/10",
        ["painDay"] = "{0}: {1}/10 on average ({2} notes, highest {3})",
        ["alarmTitle"] = "Get medical help at once if",
        ["alarmText"] = "a leg or foot becomes newly weak; numbness appears around the groin or inner thighs; passing urine or stool becomes difficult; or the pain keeps getting worse or does not ease at rest. Tell your doctor if pain starts going down the leg again.",
        // history
        ["hCompleted"] = "Completed",
        ["hSkipped"] = "Skipped",
        ["hPostponed"] = "Postponed {0} min",
        ["hDeferred"] = "Waited (call or meeting)",
        ["hIdle"] = "Away from the PC (counted as a break)",
        ["hStarted"] = "Started",
        ["hInterrupted"] = "Interrupted after {0} min",
    };

    private static readonly Dictionary<string, string> Ro = new()
    {
        ["off"] = "Oprit",
        ["pausedUntil"] = "Pauză până la {0}",
        ["outsideHours"] = "În afara programului ({0}–{1})",
        ["left"] = "{0}: au mai rămas {1}",
        ["waitsForCall"] = "{0} așteaptă să se termine apelul",
        ["waitsForMeeting"] = "{0} așteaptă să se termine ședința",
        ["dueIn"] = "{0} în {1}",
        ["testOutside"] = "Testul merge doar în programul de lucru și cu memento-urile pornite.",
        ["testBusy"] = "Alt memento e pe ecran; termină-l mai întâi.",
        ["next"] = "Urmează: {0} în {1}",
        ["starting"] = "Pornesc…",
        ["noRule"] = "Nicio reamintire nu este activă",
        ["callsOff"] = "Detectarea apelurilor este oprită.",
        ["inCall"] = "Ești în apel acum: {0}",
        ["noCall"] = "Niciun apel acum.",
        ["addRuleFirst"] = "Adaugă mai întâi o reamintire în pagina Pauze.",
        ["breaks"] = "Pauze",
        ["done"] = "Gata",
        ["startNow"] = "Începe acum",
        ["plusMin"] = "+{0} min",
        ["nextExercise"] = "Exercițiul următor",
        ["endBreak"] = "Încheie pauza",
        ["holdToSkip"] = "Ține apăsat pentru a sări",
        ["holdToSkipLeft"] = "Ține apăsat pentru a sări · {0} rămase azi",
        ["holdToSkipTyped"] = "Ține apăsat pentru a sări (apoi scrie „skip”)",
        ["typeSkip"] = "Scrie „skip” pentru a încheia această pauză:",
        ["breakSkipped"] = "Pauză sărită",
        ["comesBack"] = "{0} revine în {1} min.",
        ["nextStep"] = "Urmează: {0}",
        ["isDue"] = "{0} este acum",
        ["kindLine"] = "{0} de {1} min",
        ["hintCall"] = "Ești în apel: pauza așteaptă să se termine, amânarea nu este limitată.",
        ["hintMeeting"] = "Ai o ședință: pauza așteaptă să se termine, amânarea nu este limitată.",
        ["hintCallEnded"] = "Apelul s-a terminat. Pauza începe imediat.",
        ["hintMax"] = "Ai amânat maximul permis; pauza începe când se scurge timpul.",
        ["hintLeft"] = "Mai poți amâna {0} min.",
        ["kindPosture"] = "Schimbare de poziție",
        ["kindBreak"] = "Pauză",
        ["kindExercise"] = "Exerciții",
        ["kindMicro"] = "Reamintire scurtă",
        ["set"] = "Seria {0} din {1}",
        ["rest"] = "Odihnă",
        ["restNext"] = "Odihnă. Urmează seria {0} din {1}.",
        ["restFree"] = "Stai departe de ecran. Plimbă-te, stai în picioare sau odihnește-te întins.",
        ["reopenApps"] = "Redeschid {0}",
        ["disclaimer"] = "Sugestii generale, nu sfat medical. Confirmă-le cu kinetoterapeutul sau medicul și oprește orice mișcare la prima senzație de disconfort.",
        ["painTitle"] = "Cum simți spatele acum?",
        ["painHint"] = "0 = fără durere, 10 = cea mai mare. O atingere, păstrată doar pe acest PC; nu schimbă momentul pauzelor.",
        ["painSaved"] = "Salvat: {0}/10",
        ["painDay"] = "{0}: {1}/10 în medie ({2} note, maxim {3})",
        ["alarmTitle"] = "Cere ajutor medical imediat dacă",
        ["alarmText"] = "un picior sau o labă a piciorului devine brusc slabă; apare amorțeală în zona inghinală sau pe interiorul coapselor; urinatul sau scaunul devin dificile; sau durerea se agravează tot mai mult ori nu scade în repaus. Spune-i medicului dacă durerea începe din nou să coboare pe picior.",
        ["hCompleted"] = "Complet",
        ["hSkipped"] = "Sărit",
        ["hPostponed"] = "Amânat {0} min",
        ["hDeferred"] = "A așteptat (apel sau ședință)",
        ["hIdle"] = "Departe de PC (socotit pauză)",
        ["hStarted"] = "Început",
        ["hInterrupted"] = "Întrerupt după {0} min",
    };
}
