# Changelog

## 2.55.1
- **Breaks: the +5 / +10 / +15 min buttons work again when two reminders are due together.** A postponed longer reminder was merged straight back into the shorter one that was also due (and its due time pulled forward), so the notice came back at once and looked unchanged. A postponed reminder is now left out of that merge. Test: `A_postponed_longer_break_is_not_merged_back_by_a_shorter_one_that_is_due`. Not run on Windows (CI builds only).

## 2.55.0
- **Rehab breaks use the whole exercise list.** The rehab break now rotates through every active exercise of the sheet (the physio package first, desk and chair ones before bed and standing), not only the desk ones, so the list from the phone app shows up in the laptop breaks too. A break that does not fit where you are can be skipped. A new switch on the Rehab page (*Include bed and standing exercises*, on by default, applies at the next sync) restores the desk-only pool. Exercises can still be added on the Rehab page (*New exercise*). Tests: `RehabRotationTests`, `RehabTests`. Not run on Windows (CI builds only).

## 2.54.3
- **Breaks: a started break no longer vanishes.** The break's own full-screen overlay made Windows report a full-screen "busy" state, which the presentation check read as a presentation: the break ended within seconds and the notice came back. The presentation check now pauses while a break runs (microphone/camera calls still end it). Test: `Presentation_probe_is_off_while_a_break_runs`. Not run on Windows (CI builds only).

## 2.54.2
- **Remove git locks: no longer blocked by unrelated git processes.** A lock older than 2 minutes is stale and is deleted even when another git process (an editor, a terminal) runs; a recent one is left while git runs. A read-only lock is made writable first, the usual lock names are also looked up directly (a synced drive can hide a file from the listing), and the result is shown in a window.

## 2.54.1
- **Remove git locks** always writes its result on the row ("No lock files found in .git." or the list of removed files) instead of a short notification.

## 2.54.0
- **Repair: *Remove git locks*.** When git cannot write because a lock file is in the way (`Unable to create '….git/index.lock': File exists`, `could not write index`, common on a synced drive after an interrupted command), *Repair…* suggests *Remove git locks* first. It lists the `*.lock` files in `.git` (top level and `refs`), asks, and deletes them only when no git process runs on the PC; no work file is touched. Then run the action again. Tests: `RepoRepairTests`. Not run on Windows (CI builds only).

## 2.53.1
- **Repair menu: shorter labels.** The entries were cut off by the menu width (*git status* showed as "git…"). They now read *Status · cloud*, *Fetch · local*, *Pull, long timeout*, *Checkout main*, *Reset to origin*, with the git command as the small text.

## 2.53.0
- **Repositories: *Repair…* menu.** A repository whose last action did not work gets a *Repair…* button (also in the ⋯ menu): ready-made git actions per copy (cloud / local), the ones that fit the problem first: *git status* (branch, changes, last commits), *git fetch*, *git pull --ff-only with a long timeout* (30 min), *git checkout main*, and *Reset to origin* (asks first; uncommitted changes are lost, commits that exist only locally stay on a `devpilot-backup-…` branch). Plus *Open folder* and *Copy the output*.
- **Slow synced drives.** A pull on a clone on Google Drive / OneDrive may now take up to 10 minutes (was 3); the limit is a setting on the Repositories page (1 to 120 min). The timeout message names the limit.
- **Update: *Partial* instead of *Failed (exit code 0)*.** When the local copy was updated and installed but the cloud copy could not be pulled, the row says *Partial* and names the copy; a failure without an exit code no longer shows one. Tests: `RepoRepairTests`. Not run on Windows (CI builds only).

## 2.52.0
- **Rehab check-in: how you worked at home.** The evening questions of a home-work day now ask the position first (on a chair / lying down on the floor or bed / other), then for how long, with *deloc* (not at all) as a choice; the pain/numbness onset question applies to any position. The journal row `sedere` now reads `poz: <position>; aparitie: <when>` (the earlier text was `scaun acasa; ...`). No new sheet column, so the sheet script needs no redeploy.

## 2.51.0
- **Rehab check-in: foot map for numbness, more realistic pictures.** After choosing the side, the foot is drawn from below, the side and above (same 28 zones and numbering as the phone); the zones go in the journal row as on the phone. The body and foot pictures now have shading, hair, soft anatomy lines and zones that follow the body instead of floating circles. Tests: `FootFigureTests`. Not run on Windows (CI builds only).

## 2.50.0
- **Rehab check-in: numbness scale starts at 0.** 0 = none, written as `nivel 0/10` like the phone app. The laptop still asks only side and number; the foot zones stay on the phone.

## 2.49.0
- **Rehab check-in: pick the pain zones on a body.** The list of check boxes is replaced by a human silhouette seen from behind; click where it hurts, click again to remove. Same zones, ids and journal text as before, and the same picture as the phone app (whose rectangles became a silhouette too). Geometry and hit test live in `Core/Rehab/BodyFigure` (tests: `BodyFigureTests`). The drawing was not run on Windows (CI builds only).

## 2.48.0
- **Rehab check-in: working from home.** The morning *Where do you work today?* now has *Working from home* next to *Office* and *Home, not working*. On a home-work day the breaks (5 min every 40 min, position change) behave like at the office, including the laptop-or-phone choice; the choice is written as `locatie` / `munca_acasa` so the phone reads the same. In the evening check-in of such a day two optional questions ask how long you sat and when pain or numbness appeared; they are written as a `sedere` row. Tests: `RehabCheckinTests` (home-work day). Not run on Windows (CI only).

## 2.47.0
- **Rehab page: *Summaries* and *New exercise*.** *Summaries*: ask for today's or the weekly summary (the same request the phone app sends) and read the ones the sheet wrote; the text is shown only, never stored by DevPilot. *New exercise*: add an exercise of your own to the sheet (name, how, in bed / standing / desk); it shows as extra after the next sync. Tests: `RehabSummariesTests`. The request shapes come from the phone app's source and were not run against the real sheet.

## 2.46.0
- **Rehab page: duplicate hint.** In the card *Exercises in the breaks*, general (shipped) exercises that show the same animation as an exercise of the sheet are listed, with a button *Switch off the general duplicates* (only switches them off in the Breaks library, nothing is deleted). Nothing changes by itself. Test: `RehabDuplicateTests`.

## 2.45.0
- **Rehab page: *Today* card.** Today's medicine doses and the physio package, read from the shared journal (so a tick made on the phone shows here too). *Done* / *Partly* / *Skip* for an exercise and *Done* for a medicine write the same journal rows as the phone app (`exercitiu` "bifat manual" / "facut partial", `skip`, `medicament` "luat") at once, or from the outbox when offline. A medicine taken twice a day has two lines (the evening one is stored as `name (seara)`, like the phone). Tests: `RehabTodayTests`. The card was not run on Windows; the exact shape of `what=meds` is taken from the phone app's source.

## 2.44.0
- **Rehab exercises in the Breaks page.** New card *Rehab exercises in the breaks* (Breaks page): the intervals of the *change position* and *exercise break* reminders, how many exercises per break, and a switch for each desk/chair exercise of the sheet (physio package first). *Use the rehab programme now* applies them as the reminders; the old ones stay as presets. Switched-off exercises are skipped by the rotation. Calls, meetings and merging of close reminders work as for any reminder. The check-ins, pain and journal stay on the Rehab page. The list of exercises is on the Rehab page (card *Exercises in the breaks*), the intervals and the apply button on Breaks. **I'm in a meeting (1 h)** (Breaks page and tray menu) makes reminders wait when a call or meeting is not detected; *Meeting over* ends it. Tests: `RehabProgramTests`.

## 2.43.0
- **Detailed check-in on the laptop, like the phone.** The morning/evening card now also asks (all optional): the medicines taken **by name** (the plan is read from the sheet, `what=meds`; only those due now and not yet ticked today on any device; without the list it keeps the yes/no), **where it hurts** (the phone app's 20 back-of-the-body zones as a checklist, written with the same text), and **numbness** 1-10 with a side. Besides the check-in row it writes the same extra journal rows as the phone (`medicament`, `durere` with zones, `amorteala`, `pasi`), so the day summary reads both alike. The card scrolls on small screens. The body map and the foot map stay on the phone. Zone names on the card follow the break language (English or Romanian); the journal always gets the phone's Romanian text.
- **Rehab page: *Morning check-in now* / *Evening check-in now*.** Open either check-in before its time; once answered it counts for the day on every device and is not asked again. Already answered slots say so instead of opening. Tests: `RehabCheckinDetailTests`. Built on Linux with Windows targeting; the card was not run on Windows.

## 2.42.0
- **Rehab breaks use every desk exercise of the sheet and rotate them.** The preset *Rehab (from the sheet)* now draws on all active exercises whose context says desk or chair (the kinetotherapist's package first, then the ones added in the phone app), not only on three of the package. A rehab break shows 3 of them (setting *Exercises per break*, kept in the settings file); each finished or skipped break moves the reminder on to the next ones, so the same three do not repeat. The journal rows of a break name the exercises it really showed. Needs a *Sync now* after the update to build the pool; reminders you already applied rotate too when all their exercises are from the sheet. Tests: `RehabRotationTests`.

## 2.41.0
- **New *Rehab* page.** The *Rehab profile* card (sheet address, secret, check-in times), the back-feel note and the warning-signs card moved from *Breaks* to their own page. Breaks keeps reminders, presets, exercises and history.
- **One place for pain.** A back-feel note (0-10) is still kept locally and is now also written to the shared journal (`durere`, same as the phone app) when the rehab sheet is on, so laptop notes, laptop check-ins and phone entries sit together.
- **Last days (shared journal)** on the Rehab page: per day pain (average, highest), exercises done, skipped, medicines and steps, read from the sheet. Needs the sheet's `limit` read; shows a message when offline. No health text is stored in the repo. Tests: `RehabJournalTests`. Built on Linux with Windows targeting; not run on Windows.

## 2.40.2
- **Breaks: the Rehab profile card is now second on the page** (right after the status), not far down below *Notice and postpone*. Layout only.

## 2.40.1
- **Repositories: a local copy on another branch is flagged.** When the local copy is on a different branch than the cloud copy, the row shows `local 2.39.0 on <branch>` and the tooltip says what to run (`git switch <branch>`). Before, a pull there said "up to date" while the version stayed old. - **Repositories: *Browse…* for the install script.** Next to *Install command* a button picks the script (`.cmd`, `.bat`, `.ps1`, `.py`) and writes the command for you; it runs from the script's own folder (`cd /d "sub" && call "x.cmd"`), paths inside the repository stay relative. Typing a command still works. Tests: `InstallCommandBuilderTests`.
- Tests for the branch flag: `RepoBranchCheckTests`. Not built or tested locally (CI only).

## 2.40.0
- **Breaks: notices and check-ins in a chosen corner (default top left).** New setting *Corner for notices and check-ins* on the Breaks page moves the notice before a reminder (Start / +5 / +10 / +15), the countdown card and the rehab check-in card (Send / snooze 5-60 min) to any corner of the work area; it was bottom right before. Tray balloons (Windows toasts) stay where Windows puts them. Not built or tested locally (CI only).
- **Rehab: a free day is a valid choice of work place.** The journal row `locatie` may say `liber` (written by the phone app); the laptop then stays quiet for the day like at home.
- **Rehab: choose where you work and where the break reminders go.** The morning check-in on the laptop asks *Office / Home* and, at the office, whether break reminders come on *this laptop* or the *phone*; the choice is written to the journal (`locatie`, `pauze: devpilot | telefon | fara`) and read back by the phone app and by DevPilot on any computer. At home, or when the phone owns the breaks, this computer stays quiet that day (check-ins are not affected). Without a choice nothing changes. Not built or tested locally (CI only).
- **Rehab check-in: snooze 5 / 15 / 30 / 60 min.** The card has four snooze buttons (weekends do not follow the weekday schedule); the check-in comes back after the chosen time instead of the default repeat, and still stops when answered on any device. The evening check-in is now asked at once at its time even if the morning one was snoozed. Not built or tested locally (CI only).
- **Rehab profile: morning and evening check-in on the laptop.** With the Rehab profile on, a small card asks at 09:00 and 21:00 (editable) for pain 0–10, how you feel and whether the medicines were taken (steps in the evening), and writes the answer to the same journal as the phone (`checkin_dimineata` / `checkin_seara`, same format). It never shows during a call, a meeting, a running break or a locked screen; if not answered it comes back after 15 min (editable). Answered slots are shared: while a check-in is due DevPilot asks the sheet every 2 min whether the phone or another laptop already answered it, and the card closes; the sheet also refuses a second answer for the same slot. Offline answers wait in the outbox. Texts follow the break language (English, Romanian). Not built or tested locally (CI only).
- **Breaks: rehab profile (shared sheet).** New card *Rehab profile* on the Breaks page: with the address of the sheet's web app and a secret (stored encrypted for the Windows user via DPAPI, or in `DEVPILOT_REHAB_SECRET`; never in the config), DevPilot reads the exercise list from the sheet every hour (*Sync now* too) into the library (ids `rehab-…`) and keeps a preset *Rehab (from the sheet)* with a posture reminder and a break with the kinetotherapist's desk exercises. A finished or skipped break of those exercises is written to the journal (`exercitiu` / `skip`, device `laptop`), queued in `%LOCALAPPDATA%\DevPilot\rehab-outbox.jsonl` while offline, so the phone app and the laptops show the same day. No health text is stored in the repo; texts come from the sheet at run time. Intervals are not medically validated. Check-ins on the laptop are not part of this step. Not built or tested locally (CI only).
- **Breaks: quiet during calls and presentations.** No notice or countdown is shown while a call, a presentation or a meeting is on (setting *Stay quiet…*, on by default); the reminder waits silently and comes back after the call. A notice that is already counting down disappears when a call starts. Full-screen apps, presentation mode and screen sharing count as a call (setting, on by default), and a call stays on for 45 s after its last sign (a muted microphone no longer ends it). Not built or tested locally (CI only); screen-sharing detection relies on Windows capture records and is to be confirmed on a real Teams meeting.
- **Recovery app (Android), first skeleton** in `android/`: connection setup (URL + secret kept encrypted on the phone), a check-in screen that writes to the shared Google Sheet journal through an Apps Script gateway, and a CI workflow that builds the APK. No personal health data in the repo: medicine names come from the Sheet at run time. Not built or tested locally yet (CI only).

## 2.39.0
- **Pull waits for the synced drive.** Before pulling a clone on Google Drive or OneDrive (the cloud copy), DevPilot checks that the drive seems done writing it: the drive's temporary folders (`.tmp.drivedownload`, `.tmp.driveupload`) are empty, `.git` holds no conflict copy (`index (1)`, `main (1)`…), and nothing in `.git` (HEAD, refs, packs, `logs\HEAD`; not `index`/`FETCH_HEAD`, which `git status`/fetch rewrite) was written or created for 2 minutes. Changes made by DevPilot's own pull do not count. While busy it waits (the row shows "Waiting for the drive…"); after 3 minutes it skips that copy as *Skipped: drive still syncing*, touching nothing. The local copy is still pulled and installed. Setting on the Repositories page (on by default; quiet time 0–1800 s).
- Tests: 571 passed (19 new in `SyncedDriveTests`).

## 2.38.0
- **Left click runs a tool's main action, right click shows its options.** A tool action can be marked *Left click* (`"primary": true`, or `primaryArguments` in `devpilot.tool.json`). A left click on the tool's hub row or top-bar button then runs it instead of starting the tool; the right click (also on the top-bar button) shows the options. Tools without one behave as before.
- **ZonePilot 0.3.0 split screens from the hub.** The ZonePilot preset gets *Split screens* (`split`, the left click: draws the split overlay on all monitors), *Saved views and settings* (`manager`) and *End split* (`release`); *Layout editor* and *Configure…* are no longer featured. Existing ZonePilot entries get the three actions on update (a left-click action you chose yourself stays).

## 2.37.2
- **Fix: exercises lost their animations when the Breaks page was opened.** The animation picker in each exercise could report "nothing selected" before its list was ready and write that back, wiping the stored animation (and saving it). The picker now uses its own list and ignores that empty value; animations wiped earlier are restored once on update.
- The animation preview shows a small diagnostic line (exercise id, animation id, animations in the build, build and settings versions) to help report problems.

## 2.37.1
- **install.cmd always builds from a clean folder.** The temporary build folder kept `obj` files between installs; with a synced repository (file times differ) an old build could be reused, so the app showed the new version number but lacked recent changes. Also a test that settings saved by 2.34 get the newer animations.

## 2.37.0
- **Breaks: *Test reminder* button on every reminder** (both *Change position* and *Movement break*). It plays the reminder as it would really appear: the notice card with its countdown and sound, then the full-screen break (dimmed screens, texts, animation). Each press takes the next exercise of that reminder's list, so you can walk through them one by one. Test runs are not written to the history; it works inside work time when no other reminder is on screen.

## 2.36.1
- **Fix: the animation preview (and the animation in the exercise editor) was invisible on the light theme.** The figure was always drawn in white, meant for the dark break screen; it now follows the theme's text colour on the settings page. The break screen is unchanged.

## 2.36.0
- **Breaks: animation preview box.** On the Breaks page, pick any exercise and watch its animation (and read its steps) without starting a break. Nothing is changed or saved there.

## 2.35.0
- **Breaks: an animation for every built-in exercise** (new: stand and reset posture, shoulder rolls, calf raises at the desk, drink water, rest your eyes, abdominal bracing, glute squeeze, toe and heel). Existing settings get them on update where none was chosen. Only the side-lying clamshell has none (it moves in depth, which a side view cannot show).
- A test now checks that every built-in exercise, reminder and preset text has a Romanian version.

## 2.35.0
- **ZonePilot workspaces.** The ZonePilot page gets a *Workspaces* manager: save a set of 2, 3 or 4 apps (up to 16), each in a zone of a layout, and reuse it. Pick each app from the list of running programs (or type its name), optionally filter by window title, give the zone number, choose the layout and the monitor. *Arrange now* saves and moves the running windows (`ZonePilot workspace "<name>"`, needs ZonePilot 0.2.0 or newer).
- Every saved workspace also appears as an option of ZonePilot in the hub flyout and in its top-bar button (section *Workspaces*), so one click arranges the screen.

## 2.34.0
- **Breaks: reminders wait while the screen is locked.** A notice or a running break is closed when Windows locks (or the session disconnects); no break starts while locked. After unlocking, a lock as long as the reminder's break counts as that break (when *idle counts as a break* is on); a shorter one only delays the timers by the time locked.
- **Animations for every built-in exercise.** Settings created before the animations existed had none; each built-in exercise now gets its animation (where none was chosen).
- **Basic reminders get a default selection**: *Change position* = stand and reset posture; *Movement break* (5-12 min) = walk, hip hinge, toe and heel, wall wheel. Applied once on update; change it any time.

## 2.33.0
- **Breaks: animations for heel slides and the side bridge from the knees** (lying on the back, one heel then the other; seen from the front, hips lifting). The side-lying clamshell stays without animation (it moves in depth, which the side view cannot show).

## 2.32.0
- **Breaks: home exercises match how they are really done.** Strap raise: both calves on the ball, legs straight, the arms pull one leg up on the strap so the leg muscles stay relaxed, 2 sets per leg. Ankle over the knee: the ball is rolled slowly with the supporting leg. Both change only if you had not edited their text.
- Three more neutral suggestions (no spine bending): heel slides, side-lying clamshell, side bridge from the knees. They have no animation yet; a custom exercise can use any existing animation.

## 2.31.0
- **Breaks: how-does-the-back-feel log and warning signs.** On the Breaks page, one tap on 0-10 saves a note (no free text, local file only); the last days show count, average and highest. A fixed card lists signs that mean "stop and contact a doctor". Not medical advice.
- Calendar reader (Outlook): no second reader thread after switching the option off and on quickly; one bad item no longer stops a pass.

## 2.30.0
- **Breaks: home exercises lying down, with animations.** Lying with a ball on the knees, pressing it away; knees pulled in and stretched out on a peanut ball; ankle over the knee drawn up with the leg on the ball; straight leg raised with a strap while the other calf rests on the ball; sit to stand with a ball between the knees, up on the toes. The pelvic lift steps now say to keep the belly and back braced (if you had not edited them). New preset *At home (lying exercises)*. Muscles listed, Romanian included. Each says to stay within the range that does not hurt.

## 2.29.0
- **Breaks: exercises like the ones learned in rehabilitation, doable at the desk.** Calf raise on a step (with a rail), toe and heel alternating, knee drive at a banister (arms take part of the weight, trunk leaning slightly forward), and a seated ball press (belly braced, spine growing tall). Animations for the calf raise, the knee drive and the ball press; muscles listed for each; translated. *My program*'s hourly session now includes the knee drive, ball press and calf raise. Stop at the first discomfort, as with all of them.

## 2.28.0
- **Breaks: more exercises, with a switch to leave any of them out.**
  - Every exercise has *In my program*: switched off, it is left out of every reminder and the session length (the tick stays, so switching it on restores it).
  - New neutral exercises (no bending either way): bird dog, dead bug, hip hinge at the wall (with animations), abdominal bracing, glute squeeze. Each lists the muscles that work.
  - Exercises that bend the spine one way are labelled and ship **switched off**, with a first line saying to use them only if a physiotherapist found that direction eases the symptoms: lying face down up on the elbows, standing leaning back (extension), one knee to the chest (flexion). Their animations are included. Nothing is switched on or ticked for you.
  - Everything is translated to Romanian with the break language.
- Sources used for the suggestions are listed in `docs/BREAKS.md`. Tests: `BreakProgramTests` (+3).

## 2.27.0
- **Breaks, round 2**: an exercise program that plans itself, animations, calendar, history and its own language.
  - **Sets and exercise sessions**: each exercise has sets, a rest between sets and a time per set (at most 5 min by default, *Longest set*). A reminder can last "as long as its exercises take". New preset *My program*: change position every 25 min, and an hourly session (seated heel raise with a ball, wall wheel reach, legs raised) of two sets each. New suggested exercises: seated heel raise, wall wheel reach, pelvic lift, knee squeeze with a ball, knees to one side.
  - **Animations**: a looping stick-figure animation of how to do an exercise correctly is shown on the overlay (and in the exercise editor as a preview). Chosen per exercise; none for your own exercises unless you pick one.
  - **Re-planning**: change an interval and the next reminders are planned again from the time already worked; *Start program from now* begins every timer again. *Quiet periods* (lunch, a fixed block) hold reminders back and restart the timers when they end.
  - **Outlook calendar (classic Outlook)**: a break that would run into a meeting waits until it ends (a buffer before the meeting is configurable; tentative, all-day, declined and free items are choices). Only start, end and busy status are read, and only while Outlook is running.
  - **Close apps during a break** (off by default): per reminder, the apps listed (Teams to start with) are closed and opened again when the break ends or is skipped; never during a call or a meeting. What was closed is remembered, so a crash of DevPilot still reopens them at the next start.
  - **History**: the page lists the last 7 days: every start, postponement (with minutes), skip, wait for a call or meeting, and interruption. A break is *completed* only when it ran to its end; one cut short is logged as interrupted with the minutes done.
  - **Language of the break screens**: English or Romanian, set on the Breaks page and independent of everything else. It covers the card, the overlay, notifications, the status and the built-in exercise, rule and preset texts (texts you edited stay as written).
  - The break message no longer says "until it hurts" anywhere; movements stop at the first discomfort.
- Core: `FigureAnimations`, `BreakText`, `BreakTranslations`, `CalendarGate`, `ICalendarSource`, `IAppPauser`; scheduler, plan and catalog extended. Infrastructure: `OutlookCalendar`, `AppPauser`. UI: `FigureView`. Tests: `BreakProgramTests`, `BreakLanguageTests` (19 new).

## 2.26.0
- **Breaks** (new page): ergonomic breaks and posture reminders, built into DevPilot (one tray, one configuration, part of the backups).
  - Reminders with their own interval, length, type (change of position, break, exercises, short reminder) and display: a semi-dark overlay with a countdown, or only a card in the corner. Suggested: change position every 25 min (1 min), movement break every 50 min (8 min). Presets (*Return to work (frequent)*, *Normal*, *Light*) and your own presets. Working hours and days; *Pause 1 hour* / *Pause for today*; *Take a break now*.
  - A shorter reminder due within 5 minutes of a longer one is merged into it, and a break also restarts the shorter timers. Time away from the keyboard counts as a break when it lasts as long as the break (keep-awake nudges are not mistaken for the user coming back).
  - **Notice** N minutes before (default 2): *Start now* or postpone (+5/+10/+15 min by default) up to a total of 30 min per reminder; after that only *Start now*.
  - **Calls**: while an app uses the microphone or camera (read from Windows' privacy usage records, no admin rights) a due break waits until the call ends (+2 min), postponing is not limited, and a call that starts during a break lifts it. Apps whose microphone use is not a call can be listed.
  - **Screens**: tick which monitors get the overlay (*Identify* shows their numbers); screens where a call app (Teams, Zoom, Webex, Slack by default) has a window are left free. The overlay keeps the keyboard focus on covered screens.
  - **Urgent work**: hold *Skip* for 3 s (3 times a day); after that the word "skip" has to be typed as well. A skipped break returns after 20 min. Every skip is logged.
  - **Exercise library**: suggested general, low-risk exercises (walk, stand and reset posture, lie on your back with legs raised, breathing, shoulders, calf raises, water, eyes) plus your own, each with a duration and steps; pick them per reminder. The page and the overlay say to check them with a physiotherapist.
  - Today's numbers on the page (taken, minutes away, postponed, skipped) from `%LOCALAPPDATA%\DevPilot\breaks.jsonl`.
  - Tray menu: *Take a break now*, *Pause break reminders for 1 hour* / *Resume*. New shortcut action *Take a break now*.
- Core: `Breaks/BreakScheduler`, `BreakCatalog`, `BreakPlan`, `BreakLog`, policies (`SkipPolicy`, `IdleFilter`, `CallDetection`, `OverlayScreens`); `KeepAwakeSchedule.IsInside`; `IKeepAwakeService.LastNudgeTick`. Infrastructure: `BreakProbes`. UI: `BreakController`, `BreakCardWindow`, `BreakOverlayWindow`, `BreaksViewModel` / `BreaksView`. Tests: `BreakTests` (23).

## 2.25.0
- **Tool buttons in the hub's top bar**: a tool can also be a button in the top bar, left of the keep-awake and Repositories buttons, with a thin divider. A click opens its options at once (as a right-click on its row), so a tool is reachable without looking for it in the list. Set per tool in *Tools & groups > Look in the hub > Button in the hub's top bar*; at most two tools are shown (hub order), so the bar keeps its title and buttons on a narrow hub.
- The ZonePilot preset turns it on: its button opens Start, the layouts and *Configure…*. A ZonePilot entry added with 2.24.0 needs the box ticked once.
- Core: `HubHeader`, `ToolEntry.PinToHubHeader`, `ToolPreset.PinToHubHeader`. Tests in `ZonePilotIntegrationTests`. Not run locally (no .NET on the build box); CI on Windows decides.

## 2.24.0
- **ZonePilot as a managed tool**: *Add → Your known tools → ZonePilot*. Installed by ZonePilot's `scripts\install.cmd`, it is found at `%LOCALAPPDATA%\Programs\ZonePilot\ZonePilot.exe` without a file dialog (the path keeps `%LOCALAPPDATA%`, so the config works on another PC). The preset sets `start` / `start --autostart`, `--no-tray` when DevPilot owns the tray, process match `ZonePilot`, autostart take-over of its `ZonePilot` Run entry, tray/keep-awake/autostart through `DEVPILOT_MANAGED` and `DEVPILOT_SUPPRESS` (ZonePilot reads them), and the options of its `devpilot.tool.json`: Editor, Settings, the six layouts, Reload, Stop, settings file and log folder. Its logo comes from the manifest installed next to the exe; group and *Show in the hub* are set in the editor as for any tool.
- **ZonePilot page (Configure…)**: a new hub option opens a DevPilot page that edits `%APPDATA%\ZonePilot\settings.json`: default layout, a layout per monitor (applied with `ZonePilot apply <layout> --monitor <n>`), drag on/off and the key to hold, hotkeys on/off and each hotkey (validated like ZonePilot does). *Save and reload* changes only those fields, keeps everything else in the file, writes it atomically and calls `ZonePilot reload`. Also reachable from the tool editor (*Configure ZonePilot…*).
- New action kind **Page** (opens a DevPilot page for the tool), allowed in `devpilot.tool.json` too; older DevPilot versions do not know it.
- Core: `ZonePilotSettings`, `IToolCli`, `IPageOpener`, `ToolPreset.DefaultPath`; Infrastructure: `ToolCli`; UI: `ZonePilotViewModel` / `ZonePilotView`, `PageOpener`. Tests: `ZonePilotIntegrationTests`. Not run locally (no .NET on the build box); CI on Windows decides.

## 2.23.1
- Fix: 2.23.0 did not build. In the sign-in fix a local variable for the chosen account had the same name as the repository key in the same method (`CS0136`). Renamed; no change in behaviour. If an Update to 2.23.0 stopped with "Build failed", Update again.

## 2.23.0
- Fix: *Clone from repository* > *Choose another folder…* closed DevPilot without a message. The folder dialog was opened from inside the drive menu and took that menu as its owner; the menu closes itself when it loses the focus, and a dialog whose owner is destroyed ends the process. The dialog now opens after the menu has closed, owned by the main window, and a failure there is reported instead of fatal.
- Fix: *Fix…* for a failed sign-in did not help a clone. It ran `git pull` in the cloud copy in a window DevPilot did not wait for, never cloned the local copy and never tried again, and a failed clone had already forgotten its folder. Now *Fix…* opens a window where git can ask (Git Credential Manager may open a browser page), runs `git fetch` in each existing copy (signs in, changes no file) and clones the local copy that is missing; DevPilot waits for the window and then runs the pull or Update again by itself. A step that fails keeps the window open so the reason can be read.
- A clone that stops at a sign-in goes straight to that window and keeps the chosen folder as the Local path. Any other failed clone still forgets it.
- When the sign-in works in the window but not in the background afterwards, DevPilot says that the sign-in is not being saved and what to check, instead of repeating the same error.
- **Wrong account**: when the git configuration of the PC names another account for the site than the one the repository belongs to (git then says "could not read Password for 'https://<account>@…'"), a browser sign-in never helped, because git kept asking for the other account. The message now names the account git tried, and *Fix…* offers to use the repository owner's account for this repository only: it is saved in the repository's own git settings (`credential.https://<site>.username`, in each copy and in a new clone), then the sign-in window opens.
- "Sign-in failed" now says which kind: no saved sign-in, the repository does not exist for the signed-in account, or a refused SSH key.
- **Log on the Repositories page**: the path of `devpilot.log` with *Show the file*. Failed pulls and clones are logged with what git answered (addresses without user names or tokens), the sign-in window with its commands and outcome, and an exception outside the UI thread is logged before DevPilot closes.
- A cloud copy on a detached HEAD is cloned on the remote's default branch instead of failing on `--branch detached`.
- Core: `RepoSignIn`, `ISignInWindow`; Infrastructure: `SignInWindow`. Tests: `RepoSignInTests`. Not run locally (no .NET on the build box); CI on Windows decides.

## 2.22.1
- Fix: *Cloud path* looked impossible to set. The field was empty by default, and picking the clone's own folder (the one on the synced drive) stored nothing and cleared the field again. It now always shows the cloud copy in use (by default this clone); picking or typing another folder changes it, and clearing the field or picking this clone shows the default again.

## 2.22.0
- **Clone from repository**: a repository without a local copy shows a *Clone from repository* button (also in the ⋯ menu). DevPilot knows the repository from its cloud copy (its `origin` remote and branch). It never clones silently: a menu offers the local drives of this PC, found at run time (C first, then D, then others; the synced drive is left out), each with the folder it would get (`D:\Dev\<name>`) and the free space, or *Choose another folder…*. The folder you pick is saved as the repository's Local path and the clone starts. If the clone fails, the path is forgotten again.
- With a Local path already set but still empty, the button clones straight into it.
- Core: `LocalDrives`. Tests: `LocalDrivesTests` (drive letters are Windows-only).

## 2.21.0
- **Cloud and local copy per repository**: the gear of a repository has *Cloud path* (empty = the clone found in the folder, usually the one on the synced drive) and *Local path* (where the application runs from). With a local path, *Pull* and *Update* run on both copies: the cloud copy is only pulled; the local copy is pulled, installed, and the tools that run from it are closed and started again. A local path that does not exist yet (or an empty folder) is cloned from the cloud copy's remote and branch on the next Pull or Update; a folder with files that is not a repository is never touched. Without a local path nothing changes.
- **More actions (⋯)** on every row: pull both copies, pull only the cloud or only the local copy (or clone it), Update, Reinstall, the repository's commands, open the cloud or local folder, open a terminal in the copy that runs, and its settings.
- The row shows the local copy's version next to the cloud one ("local 2.3.0" or "local not cloned").
- A problem on the cloud copy (for example local changes) is reported but does not stop the install of the local copy; the result is then marked skipped/failed so it is not missed. *Fix…* stashes only the copy that has changes.
- Core: `RepoCopies` (copies, clone, merged result), `RepoConfig.CloudPath / LocalPath`, `RepoAction.Only`. Tests: `RepoCopiesTests`. Not run locally (no .NET on the build box); CI on Windows decides.

## 2.20.0
- **Progress bar**: a thin accent line with the action's name appears while DevPilot is busy: making or restoring a backup, starting a tool, pulling repositories (with "3 of 7") and repository commands or Update. It shows at the top of the main window and under the hub header, and disappears when nothing runs. It only displays work that already runs in the background, so it does not slow anything down.
- Core: `ActivityTracker` (several actions at once show the latest plus "(+N)"). Tests: `ActivityTrackerTests`. Not run locally (no .NET on the build box); CI on Windows decides.

## 2.19.1
- Fix: a hidden git pull on a repository whose sign-in had expired made Git Credential Manager open a browser page nobody could answer, and the pull ended as "Timed out" after three minutes. git now runs with `GCM_INTERACTIVE=never`, so the pull fails at once as "Sign-in failed" and *Fix…* offers to sign in once in a window.

## 2.19.0
- **Fix… for local changes**: when a pull or Update is skipped because tracked files have uncommitted changes, the row now shows *Fix…*. It lists the files and asks: *Yes* sets them aside (`git stash`), pulls and puts them back; *No* sets them aside and pulls, keeping them in the stash; *Cancel* does nothing. Nothing is deleted; if the pull fails or the restore conflicts, the changes stay in the stash and the message says so. After a skipped Update, *Yes*/*No* also run the install step once the pull brought new commits. Never automatic: the pull itself still never stashes.

## 2.18.1
- A pull skipped because of uncommitted changes now names the changed files (up to three, then "+N more") and *Full output* shows `git status`, so you can see which file blocks it.

## 2.18.0
- **Fix… button**: when the last action of a repository failed because git needed a sign-in (hidden command or pull), the row shows *Fix…* next to *Full output*. If the remote address names a user (`https://user@host/…`) it shows old → new, and on *Yes* sets the address without the user (git then uses the sign-in saved for the site) and runs the action again; the message tells how to undo it. *No*, or an address without a user, opens the action once in a window to sign in.
- The full-output window wraps long lines.
- Core: `RepoRemote.StripUser`; `RepoSyncService.GetRemoteUrlAsync / SetRemoteUrlAsync`. Tests: `RepoRemoteTests`.

## 2.17.2
- Fix: the full-output window opened behind the hub panel (the panel stays on top), so a click seemed to do nothing. The window is now on top, and a visible *Full output* button sits next to the status of every row that has a message (page and hub panel); clicking the message still works.
- A hidden command that fails because git needs a sign-in now says so at the end of its output and suggests *In a window* once (or signing in to git for that remote).
- Includes 2.17.1 (the 2.17.1 code was merged without its version bump, so the installed build still said 2.17.0): hidden commands run with git prompts off, so they fail at once with git's message instead of waiting for the 10-minute timeout (use *In a window* for a command that needs input); after a command in its own window the row's version is read again every few seconds until it changes; a plain *Pull* / *Pull selected* of DevPilot's own repository that brings new commits now installs them like *Update* (the automatic scheduled pull still only pulls and never restarts DevPilot).

## 2.17.0
- **Full output on click**: click the message under a repository (Repositories page or hub panel) and a window opens with everything the last action printed, as in a console: `git pull`, each step of Update (`$ command` and its output), install output, a command's output. *Copy all* copies it. Works for successful results too. (Notifications are not clickable; the row keeps the text until the next action.)
- **Update closes the tool when the plain `git pull` was all you had**: Update only offered itself when DevPilot found a tool by path or an install step, so a tool started through a shortcut or launcher was never closed. The gear now lists every tool of the hub: tick the ones to close and start again (tools found by path are shown ticked and locked), and tools whose arguments name the repository are found too. The row summary says "no tool linked" when none is.
- **DevPilot updates itself**: Update on the DevPilot repository pulls, then closes DevPilot, runs `scripts\install.cmd` in a window of its own (kept open on failure), and the new version starts by itself; start-with-Windows is kept as it was. Nothing happens when already up to date.
- Core: `RepoPullResult.Output / Transcript`, `RepoCommandResult.FullOutput / Transcript`, `RepoOutput`; `RepoConfig.ToolIds`; `RepoUpdatePlan.SelfUpdate`, `RepoUpdatePlanner.SelfUpdateCommand / IsAutoMatch`; `RepoSyncService.SelfUpdateRequested / AutostartProbe`. Tests: `RepoUpdateTests` (self update, linked tools, arguments match, full output).

## 2.16.0
- **Version of each repository**: the Repositories page and the hub panel show the version of every clone next to its branch (hover: which file it came from and the commit). Read from the files only, nothing is run: `devpilot.tool.json`, `Directory.Build.props` / csproj `<Version>` (app project first), `pyproject.toml`, Python `__version__` / `VERSION` (`version.py` or a package `__init__.py`, also under `src\`), `package.json`, `VERSION` / `version.txt`; otherwise the short commit.
- **Old → new after Pull and Update**: the result line and the notification read "2.14.0 → 2.15.0 · 3 files changed…", or "2.15.0 (unchanged)" when the pull did not change the version; *Already up to date* and *Reinstall now* name the current version. It is the version in the clone, not of the running program.
- Core: `RepoVersion` (reader, short commit from the `.git` files incl. packed refs and worktrees, change text), `RepoVersionInfo`; `RepoPullResult.Before / After / VersionChange`; `RepoScanner.GitDir`. Tests: `RepoVersionTests` (each source and its order, MSBuild property refs ignored, commit fallback, packed refs, detached HEAD, change text, pull with a fake git, real git round trip with a version bump).

## 2.15.0
- **Update** on a repository (the row button in the hub panel and on the Repositories page): `git pull`, and when something new came, **close the running tools of that repository, run its install step, and start them again**. Nothing is closed or installed when the repository is already up to date; a repository with uncommitted changes is skipped; after a failed install the tools stay closed and the result says so (with the last lines of the install output). The row shows each step ("Update: closing ScreenPilot…").
- **Automatic preset, different for each kind of project**: *Python* uses the repository's install script (`Install.bat`, `install.cmd`, `scripts\install.cmd`, `.ps1`), else `pip install -r requirements.txt` in its `.venv`; *C#* uses the install script if there is one, else `dotnet build <solution or project> -c Release`. Which tools to close: the process-type tools DevPilot manages that start a program from inside the repository. Only tools that were running are started again.
- Per repository (gear on the row): switch Update off, switch closing/starting the tools off, type your own install command (empty = automatic), *Reinstall now* (the same without the pull), and when the plain *git pull* button is also shown (Automatic = only when there is no Update). The editor shows what Update will do for that repository.
- DevPilot's own repository is never updated from inside DevPilot (the running program would be replaced): close it and run `scripts\install.cmd`.
- Fix: stopping a tool on purpose (Stop in the hub, or an update) no longer makes the monitor start it again through auto-restart.
- Core: `RepoUpdatePlanner`, `RepoAction` kinds (pull / update / command), `IToolControl`; `RepoSyncService.UpdateAsync`; `ToolControl`. Settings: `Repos.Items[].Pull / UpdateEnabled / InstallCommand / RestartTools` (replaces `IncludePull` from 2.14.0). Tests: `RepoUpdateTests` (detection, scripts, dotnet build, venv pip, tool matching, actions, and the update flow with fakes: order, up to date, local changes, failed install, only running tools, restart off, tool that does not start, reinstall).

## 2.14.0
- Hub: the sync button in the header now opens a **repositories panel** (it stays open until you close it with X or Esc): every repository with a tick, *Pull selected*, a coloured dot and the result for each repository as it finishes, and one button per row. Tray menu: *Repositories…* opens the same panel; *Pull repositories* still pulls the ticked ones at once.
- **Commands per repository** (Repositories page > the gear on a row): add commands with a name and a command line (for example `dotnet build -c Release` or `Install.bat`), run through `cmd.exe` in the repository folder. *In a window* off (default): runs hidden, the end of the output is shown on the row and a notification says done or failed (exit code and last line); stops after 10 minutes. *In a window* on: opens a console that stays open (`cmd /k`), so an error can be read. A command never waits for keyboard input (hidden mode closes its input). *Offer git pull for this repository* can be switched off.
- **One button, several actions**: the row button runs the only action directly (its label says which: *Pull* or the command name). With a pull plus commands, or several commands, it opens a menu with one button per action.
- A command and a pull never run on the same repository at once: a pull of all skips a repository that runs a command ("Skipped: command running"), and a command is refused while a pull of all runs.
- Core: `RepoConfigs` (actions per repository, repair of the settings), `RepoCommandRunner` (cmd.exe arguments, result, output tail), `ICommandRunner`; Infrastructure: `ShellCommandRunner`; `RepoSyncService.RunCommandAsync`. Settings: `Repos.Items` in config.json. Tests: `RepoCommandTests` (actions, repair, round trip, outcomes, busy handling with fakes, and real `cmd.exe`: output, exit code, working folder, no wait for input, timeout).

## 2.13.0
- New **Repositories** page and *Pull repositories* (hub header button, tray menu): choose the folder that holds your clones once; DevPilot finds the git repositories in it (3 levels deep, not inside a repository, not in `node_modules`/`bin`/`obj`/virtual environments) and lists them with their branch. Tick the ones to pull (new clones are ticked automatically), then pull them all, or one with its own *Pull* button.
- Safe by design: a repository with uncommitted changes to tracked files is skipped; the pull is `git pull --ff-only`, so DevPilot never merges, rebases or stashes. Repositories are pulled one after another. git runs hidden, with English output and terminal prompts off (a missing sign-in fails instead of hanging). Each repository shows its result: updated (with the change line), up to date, skipped (local changes / no upstream / diverged), not trusted by git (dubious ownership, with the command to fix it), sign-in failed, remote unreachable, git not found, timed out.
- Automatic pull (off by default): once when DevPilot starts, or at start and every N minutes (5–1440); optionally notify only when something changed or needs attention. Not run in the CI smoke test.
- Core: `Core/Repos/RepoScanner`, `Core/Repos/RepoPull`, `IGitRunner`; Infrastructure: `GitRunner`, `RepoSyncService`; settings: `Repos` in config.json. Tests: `RepoPullTests` (scanner, output classification, safety rules with a fake git, and a real git round trip: update, skip on local changes, refuse to merge diverged branches, no upstream). Docs: `docs/REPOS.md`, `TESTING.md`.

## 2.12.1
- Egress Guard page: a traffic light per tool (red = blocked, a connection outside the allowlist or a high-risk finding; amber = not approved, changed since approval, not scanned or warnings; green = approved and the last scan is clean) with the reason shown next to it. Findings and recent events are now one scrollable, selectable text box each (with a Copy button) capped at 60 findings, instead of thousands of controls that made the page slow and could freeze it. Core: `GuardTrafficLight`, `GuardFindingsText`. Tests: `GuardLightTests`.

## 2.12.0
- Egress Guard: incident reports. A connection outside the allowlist now writes a plain-text report to `%LOCALAPPDATA%\DevPilot\incidents\` (tool, start path, processes, destination, verdict and why, allowlist in force, recent events, what to do). In `block` mode the tool is stopped *and marked Blocked* (auto-restart no longer restarts it) and a dialog offers to open the report; in `monitor` mode only a notification. Core: `GuardIncident`, `IncidentReport`; `EgressMonitorService.IncidentRecorded` replaces `NotificationRequested`.
- Deny terms: `*` matches up to 40 characters (`project*alpha`), `re:` starts a regular expression; plain terms are unchanged. Used by the scanner, the pre-flight check and `scripts/check-secrets.ps1`. Broken patterns are counted (`LocalPolicy.InvalidTermCount`), never shown. Tests: `DenyTermAndIncidentTests`. Built and tested from a local copy (307 tests pass); not run on a live tool yet.

## 2.11.0
- Egress Guard, step 11 of 11: docs (`docs/GUARD.md`, `network` block in `docs/INTEGRATION.md`) and version 2.11.0. The Guard is new in this release: modes off / monitor (default) / block, scan, approval and drift, runtime monitor, soft offline, kill switch, pre-flight check, repo secret check. Details per step below. Untested on a real Windows desktop; see `docs/GUARD.md` for limits.
- Egress Guard, step 10 of 11 (repo hygiene): `backups/` is git-ignored; CI runs `scripts/check-secrets.ps1` (generic secret patterns in tracked files, same shapes as the scanner's `secret` rule; Guard rules and tests are excluded). The same script runs as a pre-commit hook (`scripts\install-hooks.cmd`, staged files only) and, when `%APPDATA%\DevPilot\policy.local.json` exists, also checks its deny terms; a match reports the file only, never the term. Not run locally; CI pending.
- Egress Guard, step 9 of 11: pre-flight text check. Tray menu > *Check clipboard before pasting into AI* and *Check a file before pasting into AI…* look for terms from the local deny-list and for common secrets and personal data (private keys, access keys, passwords and tokens in assignments, e-mail addresses, IBANs and payment card numbers that pass their checksum, international phone numbers). The result shows only the category, line and column of each hit and never the matched text. Files up to 2 MB. It is a safety net, not a guarantee. Logic in `Core/Guard/TextPreflight`; tests: `TextPreflightTests`. Not run locally; CI pending.
- Egress Guard, step 8 of 11: new **Egress Guard** page in the main window (sidebar, after Monitor). Mode selector (off / monitor / block) with what each does, *Pause / Resume external access*, local-policy status (found / unreadable, never its content), and per tool: status (Not reviewed / Approved / Blocked / Changed since approval), *Scan* (findings with severity, rule, file:line, why and how to fix), *Approve* (stores the current files, git remote and the allowlist you edit here: hosts one per line, ports, *needs no external access*), *Block*, *Reset*, and a *Start offline (soft)* switch. *Scan all* and *Export report* (JSON with rule ids, files, line numbers and counts only; no messages, so no deny-list term or secret can appear). *Recent events* lists connections outside an allowlist or from tools with none (kept in memory only). Core: `AllowlistText`, `GuardReportExporter`. Tests: `GuardTextsTests`. Not run locally; CI (with the UI smoke test of every page) pending.
- Egress Guard, step 7 of 11: kill switch. Tray menu > *Pause external access* / *Resume external access* (`KillSwitchService`): pausing stops the running tools that could use the network and makes the launcher refuse to start them (any guard mode, including off) until you resume; a tool whose allowlist says `allowNone` and non-process entries (folders, URLs) are left alone. The state is saved in the config (`Guard.Paused`), so it survives a restart. `GuardManifest.Network` reads the manifest's `network` block in one place. Tests: `KillSwitchTests`. Not run locally; CI pending.
- Egress Guard, step 6 of 11: soft offline mode. A tool with `GuardOffline` starts with `HTTP_PROXY`, `HTTPS_PROXY` and `ALL_PROXY` pointing at `http://127.0.0.1:9` (nothing listens there), an empty `NO_PROXY` and `DEVPILOT_OFFLINE=1`; the tool's own extra environment can still override. It only affects tools that honour proxy variables, so it is not a security boundary. No switch in the UI yet (step 8). Tests: `SoftOfflineTests`. Not run locally; CI pending.
- Egress Guard, step 5 of 11: runtime monitor. `EgressMonitorService` polls the TCP connection table (IP Helper API: no packet capture, no driver, no admin rights; TCP only because UDP has no remote endpoint) every 5 s for the processes DevPilot manages and their children, and compares each new connection with the tool's allowlist (what was approved, else the `network` block of `devpilot.tool.json`; declared hosts also match by forward-resolved IP). `monitor`: log + a rate-limited notification (once per tool/host/port per 10 min) for a connection outside the allowlist; `block`: the tool's process tree is stopped; a tool with no declared allowlist is only logged in every mode. Loopback is ignored; `alwaysAllowedHosts` of the local policy applies to all tools. Recent events are kept in memory (`GuardEventLog`) for the Guard page. Tests: new `RuntimeGuardTests` (includes a live TCP-table check). Not run locally; CI pending.
- Egress Guard, step 4 of 11: approval gate. A tool is Unreviewed, Approved, Blocked or Drifted (`Core/Guard/ApprovalGate`, state stored per tool in the config). New setting `Guard.Mode` (`off` / `monitor` default / `block`). The launcher now asks `IGuardGate` before starting a tool that runs a process: in `block` mode only an Approved tool with unchanged files and git remote starts, in `monitor` everything starts and the log notes a warning, `off` checks nothing. Tools in shared folders (drive root, Windows, Program Files) are identified by their program file only, so a start never hashes a whole folder; files over 64 MB are identified by size. The check runs off the UI thread and fails open in monitor mode. No UI yet (page comes in step 8). `EgressMode` moved to `DevPilot.Models`. Tests: new `ApprovalGateTests`. Not run locally; CI pending.
- Egress Guard, step 3 of 11 (internal): `Core/Guard/Provenance` reads the git remote (credentials stripped) and commit from the `.git` files without git.exe, and hashes a tool's files (SHA-256 manifest, skipping `.git`, `bin`, `obj`, `node_modules`…, 5000 files max). `GuardApprovals` creates an approval (stored per tool in the config as `GuardApproval`: digest, remote, commit, date, mode, allowlist) and `CheckDrift` reports NotApproved / Unchanged / Changed when files or the remote differ. Tests: new `ProvenanceTests`. Not run locally; CI pending.
- Egress Guard, step 2 of 11 (internal): `Core/Guard/ToolScanner` scans a tool folder (C#, Python, JS/TS, PowerShell, batch, config; skips `bin`, `obj`, `node_modules`, `.git`; 3000 files, 512 KB per file) for HTTP/socket/FTP/SMTP clients, hard-coded URLs and IPs, telemetry, auto-update, uploads, clipboard/screen/key capture, process spawning, persistence, AI clients, embedded secrets and local deny-list terms. Rules are JSON data (`GuardRuleSet`), each with a short why and fix. Findings never contain the matched text. Tests: new `ToolScannerTests`. Not run locally; CI pending.
- Egress Guard, step 1 of 11 (internal, no visible change): Core/Guard model (`EgressMode`, `GuardFinding`, `GuardReport`), `ToolNetworkPolicy` for an optional `network` block in `devpilot.tool.json` (hosts with `*.` wildcard, ports, `allowNone`), and `LocalPolicy` read from `%APPDATA%\DevPilot\policy.local.json` (optional, never logged). Tests: new `GuardModelTests`. Not run locally (no .NET SDK in the authoring environment); CI result pending.

## 2.10.0
- Groups: each group header can have its own logo (.png/.ico/.jpg/.bmp, or the icon of an .exe/.dll/.lnk; it replaces the symbol), a title centred on the row, a larger title (Large / Extra large), a font (hub font, Semibold, Serif, Monospace), bold and italic. Set in Tools & groups > group > Look, with a live preview. Only the header changes; the tools under it keep the hub's look. The count and the chevron stay on the right.
- Backup: group logos are saved in the .zip and restored like tool logos; paths under the old user folder are adapted too.
- Logic in `DevPilot.Core/Hub/GroupHeaderLook.cs`; tests: new `GroupHeaderLookTests`. CI (Windows): build OK, 184/184 tests passed, UI smoke test OK on all pages with 0 binding errors.

## 2.9.0
- Tools & groups > Add > *From a project folder…*: pick a cloned repository and DevPilot works out how to start it. It recognises a `devpilot.tool.json`, a Python package (`python -m`, also under `src`) or script (using the project's `.venv` when present), a C# program (the built `.exe`, else `dotnet run`), a Node app (`npm start`), a launcher script (`start`/`run` `.cmd`/`.bat`/`.ps1`) or a single `.exe`; a known tool (ScreenPilot…) also gets its preset. Anything else is added as a folder. The scan only reads names, 3 levels deep, skips `.git`, `node_modules`, `bin`-like and virtual-environment folders and stops after 1500 entries, so large solutions stay fast. Logic in `DevPilot.Core/Detection/ProjectScanner.cs`.
- Tests: new `ProjectScannerTests`. Not run locally (no .NET SDK in the authoring environment); CI result pending.

## 2.8.0
- Tools & groups: the tool editor explains its fields. Under "What it starts", *How to fill in these fields* lists, for the chosen type (program, Python, PowerShell, batch, command line, folder, link, SSH, WSL…), what each field does with copy-ready examples; *What the other settings mean* covers tokens, hover options, process recognition, health URL, autostart, environment and tray. The text lives in `DevPilot.Core/Help/ToolHelp.cs`.
- Tests: new `ToolHelpTests`. Not run locally (no .NET SDK in the authoring environment); CI result pending.

## Unreleased
- `scripts/install.ps1` now builds from a local copy in `%TEMP%`, like `install.cmd`, so a repository inside Google Drive / OneDrive no longer fails with "Access to apphost.exe is denied".

## 2.7.0
- Virtual Typer: images from the clipboard. The HUD saves the image as a PNG (kept 24 h, max 20 files) and types its path, so a chat that cannot paste images can still reference it. See `docs/TYPER.md`.

## 2.6.0
- Virtual Typer: clipboard history. The last 10 copied texts are kept in memory only (excluded password-manager copies are skipped) and can be picked in the HUD; switch and Clear button in the HUD. See `docs/TYPER.md`.

## 2.5.1
- Virtual Typer: line breaks are typed as Shift+Enter by default (HUD switch `Line break = Shift+Enter`), so multiline text no longer sends a chat message at the first line break.

## 2.5.0
- Virtual Typer: floating HUD that types the clipboard text into the focused window with SendInput (Unicode, multiline), with delay and countdown settings, global Esc stop, stop on window change, confirmation for long texts. Launch from a hub header button or Ctrl+Alt+T (new configs; add the "Virtual Typer" hotkey in Settings on existing ones). See `docs/TYPER.md`.
- Tests: new `TyperTests` (plan, session, options). Not yet run: written without a .NET SDK, CI result pending.
