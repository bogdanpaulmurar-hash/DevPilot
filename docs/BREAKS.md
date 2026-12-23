# Breaks

Ergonomic breaks and posture reminders, built into DevPilot (page *Breaks*). DevPilot keeps the single tray icon, the
configuration (`Breaks` in `config.json`, part of the backups) and the start with Windows.

## How a reminder runs

```
Waiting ──(notice time)──▶ Notice ──(due)──▶ Running ──(time up)──▶ Waiting
              │                 │  ▲              │
              │      Postpone   │  │ call ended   │ call starts
              └─────────────────┘  └── Deferred ◀─┘
```

- **Reminders** (rules): every *N* minutes of work, lasting *M* minutes, shown as an overlay or a card, with a list
  of exercises. Only one reminder is active at a time.
- **Merge**: a shorter reminder due within 5 minutes of a longer one is replaced by the longer one. When a break ends,
  every reminder that is not longer than it starts over.
- **Time away**: when the real idle time reaches a reminder's length, that reminder starts over (the break was taken).
  Input sent by DevPilot's own keep-awake (mouse nudge, F15) does not count as the user being back
  (`IKeepAwakeService.LastNudgeTick`, `IdleFilter`).
- **Working hours / pause**: outside the hours, on other days or while paused nothing is counted; timers start fresh
  when work time begins. A break already running is allowed to finish.

## Program, quiet periods, sets

- Changing an interval re-plans the next reminder from the time already worked (a short debounce lets typing settle);
  *Start program from now* starts every timer again. A *quiet period* (days and hours) holds reminders back; the timers
  start fresh when it ends, as after a pause.
- An exercise has sets, a rest between sets and a time per set (`MaxSetMinutes`, default 5). A reminder with *Lasts as
  long as its exercises take* gets its length from them (`BreakPlan`). The shipped *My program* preset is a position
  change every 25 min plus an hourly session; with the default *Merge* window (10 min) a position change that falls
  inside a session is absorbed by it.

## Notice and postpone

The notice card appears *Notice before* minutes ahead (0 = the break starts without a notice; a notice always gives at
least 30 s). It never takes the keyboard focus. Postpone choices (default 5/10/15) are offered while the total postponed
for this reminder stays within the cap (default 30 min); after that only *Start now*.

## Calls

A call is detected when an app is using the microphone or the camera, read from the per-user usage records Windows keeps
for its privacy settings (`HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\{microphone,webcam}`:
`LastUsedTimeStart` set and `LastUsedTimeStop` = 0). No admin rights, no audio is read. During a call:

- a notice still appears, postponing is not limited;
- a due break becomes *Deferred* and nothing is covered; when the call ends it comes back as a notice after
  *After a call, wait* minutes;
- a call that starts during a break lifts the overlay (the break is deferred).

Also counted as a call: a full-screen app, presentation mode or a screen share (Windows capture records), and a call
stays on for *Keep a call on after its last sign* seconds so a muted microphone does not end it. With *Stay quiet…* (default)
no notice or countdown is shown meanwhile; the reminder waits silently.

Apps whose microphone use is not a call (dictation, recorders) can be listed and are ignored.

## Calendar

With *Do not start a break during a meeting*, DevPilot reads the busy times of **classic Outlook** through COM
(`OutlookCalendar`, late bound, on its own thread every 3 minutes, next 24 hours): start, end, busy status, all-day and
declined flags only, never subjects, places or people. Outlook must already be running; DevPilot never starts it. A break
that would overlap a meeting (its length plus the buffer before the meeting) is deferred until the meeting ends, like a
call, and postponing is not limited meanwhile (`CalendarGate`). Tentative items count by default; all-day, declined and
free items do not. New Outlook has no COM interface and is not supported.

## Screens

The overlay covers each ticked monitor (device names in `ExcludedMonitors` are left out). With *Leave free every screen
where a call app has a window*, monitors that show a visible, non-minimised window of one of the call apps
(`ms-teams`, `Teams`, `Zoom`, `Webex`, `CiscoCollabHost`, `slack` by default) are left free. If no monitor is left, the
break is shown as a card. While the overlay is up, a window brought forward on a covered monitor loses the focus to the
overlay again within a second. No keyboard hook is used.

## Urgent work

*Hold to skip* for `SkipHoldSeconds` (default 3) ends the break. After `SkipsPerDay` skips (default 3) the word "skip"
has to be typed as well. The skipped reminder returns after `SkipRetryMinutes` (default 20). Skips are logged.

## Exercises

The library ships general, low-risk suggestions (walking, standing, lying with legs raised, breathing, shoulders,
calf raises, water, eyes) and takes your own. The overlay shows them in the order ticked, each for its own duration;
the time left is rest. They are suggestions only; the page and overlay say to check them with a physiotherapist.

An exercise can have an **animation** (`FigureAnimations`): a looping stick figure drawn by `FigureView` from keyframed
joint angles, shown on the overlay and as a preview in the editor. Animation ids are stored in the configuration and
never renamed; your own exercises have none unless you pick one.

**Switching exercises off and spine direction.** Each exercise has *In my program*; off means it is used nowhere. The
shipped exercises carry a label: *neutral* (stabilising, no bending either way; on), or *extension* / *flexion*
(bending one way; **off**, with a warning as the first step). Which direction suits a disc problem differs between people
(a physiotherapist finds it by testing movements and watching whether the symptoms move toward the back and away from
the leg), so DevPilot never switches a directional exercise on by itself and no default program contains one.
Sources behind the suggestions: StatPearls, *McKenzie Back Exercises* (NCBI Bookshelf NBK539720); an orthopaedic
clinic's lumbar herniated disc physical therapy prescription (phases, directional preference, no flexion-based
strengthening early on); Romanian physiotherapy guides on movements to avoid and to do (kinetic.ro, homekineto.ro,
romedic.ro). They are general information, not a plan for any one person.

## Closing apps

A reminder can close the apps listed under *Apps to close* (Teams by default in the list) while it runs. Apps are asked
to close, and stopped after 4 s if they stay in the tray; they are opened again when the break ends, is skipped or
DevPilot stops. `%LOCALAPPDATA%\DevPilot\breaks-closed.json` remembers what was closed so a crash is repaired at the next
start. Never during a call or a meeting; off unless ticked per reminder.

## Language

Everything the break screens say follows *Language of the break screens* (English or Romanian, `Breaks.Language`), not
any other setting. Built-in exercise, rule and preset texts are translated (`BreakTranslations`); a text you changed is
left alone. Add a language by extending `BreakText`.

## Log

`%LOCALAPPDATA%\DevPilot\breaks.jsonl`, one JSON line per event (time, reminder name, outcome, minutes): completed,
started, completed, interrupted (cut short, with the minutes done), idle (time away), postponed, deferred (call or meeting), skipped. A break is completed only when it ran to its end. The page shows the last 7 days. Used for the daily summary and the skip allowance; nothing else
is stored.

## Back-feel log
One tap on 0-10 saves a note to `%LOCALAPPDATA%\DevPilot\breaks-pain.jsonl` (time and score only, never sent anywhere). The page shows the last days. A fixed card lists signs that call for a doctor; it is informational, not medical advice.

## Screen lock
While Windows is locked (or the session is disconnected) no reminder starts and any notice or running break is closed. After unlocking, a lock at least as long as a reminder's break counts as that break (if *idle counts as a break* is on); a shorter lock only delays the timers by the time locked. Detection: the input desktop cannot be opened while the lock screen is shown.

## Animation preview
The *Animation preview* box on the Breaks page plays the animation of any exercise in the list, with its steps; it changes nothing.

## Test reminder
Each reminder has a *Test reminder* button: the notice card and the break appear exactly as for real, with one exercise of the list (the next one on each press). Not written to the history; inside work time only.


## Rehab profile (shared sheet)

The **Rehab** page holds: the sheet card below, the back-feel note (0-10, also written to the journal as a `durere` row when the
sheet is on, like the phone app does), the fixed warning-signs card and *Last days (shared journal)*: per day the pain
(average, highest; from pain notes and check-ins), distinct exercises done, skipped ones, medicines and steps, read from the
sheet (`limit=400`) so the phone and the laptops show the same days. The Breaks page keeps only reminders, exercises and history.

For a recovery programme that is also followed on a phone app: the **Rehab profile** card on the **Rehab** page (own entry in the menu, since 2.41.0) connects to
the Apps Script web app of a shared sheet.

- **Exercises in.** Every hour (and on *Sync now*) the active rows of the sheet's exercise tab become library exercises
  with ids `rehab-<code>`; ones that left the sheet are removed, your own exercises are untouched. The preset
  *Rehab (from the sheet)* is refreshed: a posture reminder (every 20 min, card) and a break (every 40 min, 5 min) with up
  to three desk exercises of the package marked as validated by the kinetotherapist. Apply it from *Presets*; the intervals
  are suggestions, not medically validated, and can be edited like any preset.
- **Breaks out.** A completed or skipped break writes one journal row per sheet exercise in it (`exercitiu` or `skip`,
  device name from the card). Rows wait in `%LOCALAPPDATA%\DevPilot\rehab-outbox.jsonl` when offline and are sent in order;
  each row has its own id, so a retry never duplicates it.
- **Secret.** Typed in the card (stored encrypted for the Windows user, DPAPI, file `rehab.secret` in the data folder) or
  set in the environment variable `DEVPILOT_REHAB_SECRET`. It is never written to `config.json`, the outbox or the log.
- **Texts.** Exercise names and descriptions come from the sheet at run time and live only in the local config; the repo
  holds no health text.
- **Check-ins.** With *Morning and evening check-in* on (default), a card asks at the morning time (09:00) and the evening time
  (21:00) for pain 0–10, how you feel, medicines taken yes/no and (evening) steps. It waits during calls, meetings, a running break
  and a locked screen, and comes back every *Ask again after* minutes until answered. The slot id (`date|checkin_dimineata` or
  `date|checkin_seara`) is the same on every device: while one is due DevPilot reads the answered slots from the sheet every
  2 minutes and closes the card when another device answered; the sheet itself refuses a second answer for a slot. An answer given
  offline waits in the outbox and counts as answered on this computer at once. The card also takes, all optional: the medicines
  by name (plan from `what=meds`, due now and not yet ticked today), pain zones (the phone app's 20 zones as a list) and numbness
  1-10 with a side; they are written as the same extra rows the phone writes. *Morning/Evening check-in now* on the Rehab page
  opens either card before its time.
