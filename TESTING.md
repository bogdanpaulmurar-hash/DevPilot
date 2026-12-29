# Testing

Manual test steps per version (what you do → what should happen). Automated tests run in GitHub Actions.

## 2.54.0 — Remove git locks

1. In a test clone create an empty file `.git\index.lock`, then run *Pull* on its row → fails with `index.lock … File exists`; *Repair…* lists *Remove git locks* first.
2. Run it → a window lists `.git\index.lock`; *OK* → the row says *Remove git locks: Done* and the file is gone; *Pull* works again.
3. Start a long git command (for example `git gc` in a big clone) and try again → *Skipped*, nothing deleted.
4. With no lock files → "No lock files found".

## 2.53.0 — Repair menu, slow synced drives

1. Repositories → a repository with a cloud copy on Google Drive: *Update* while the drive is slow → the row says *Partial* (not *Failed (exit code 0)*), names the cloud copy and a *Repair…* button appears.
2. *Repair…* → the first entries are for a timeout: *Pull, long timeout · cloud*. Run it → the row shows the result; *Full output* shows what git printed.
3. *Repair… → All repairs · cloud copy → Status* shows the branch and last commits; *git fetch* changes nothing in the folder.
4. A copy on a feature branch (the version line says "on …") → *Repair…* suggests *Checkout main*.
5. *Reset to origin* asks first; *Cancel* does nothing. On a test clone with a local commit: *OK* → files equal origin, `git branch` lists `devpilot-backup-…` with the commit.
6. Repositories → settings card: *A pull on a synced drive may take up to N minutes* (default 10); set 1 and pull a big drive clone → "Timed out" names 1 min.
7. *Copy the output* → paste into a note: the same text as *Full output*.

## 2.43.0 — detailed check-in, check-in buttons

1. Rehab page → *Morning check-in now*: the card opens in the corner with pain, feeling, medicines (a tick list with the names due this morning, if the sheet has a plan; else yes/no), *Where does it hurt* (collapsed list of 20 zones), *Numbness* 1-10 with *Left/Right*, note. *Send*.
2. The sheet journal gets the check-in row plus one `medicament` row per tick, a `durere` row with the zones, an `amorteala` row and (evening) a `pasi` row; the phone shows them like its own.
3. Press the button again → "already answered today"; the evening button works the same, and at 21:00 the evening card is not asked again.
4. Tick a medicine on the phone first → it is no longer offered on the laptop.
5. A normal due check-in (09:00 / 21:00) shows the same card; *Later* buttons still work.

## 2.42.0 — rotating rehab exercises

1. Rehab page → *Sync now*. Breaks → Presets → *Rehab (from the sheet)* → *Use this preset*. The *Rehab break* reminder lists 3 exercises (the package ones first).
2. *Test reminder* on it or wait for a break; finish or skip it → the reminder now lists the next 3 (it wraps round after the last). Exercises you added in the phone app (context *birou* or *scaun*) appear in the rotation.
3. The journal shows one `exercitiu` / `skip` row per exercise that break really showed.

## 2.41.0 — Rehab page

1. The menu has *Rehab* right after *Breaks*. The Breaks page no longer has the Rehab profile and back-feel cards.
2. Rehab: sheet address, secret and check-in times are as before (values kept); *Sync now* still reads the exercises.
3. Tap a 0-10 button → "saved" line; with the sheet on, the phone app (or the sheet) shows a `durere` row from `laptop`; offline, it is sent later.
4. *Last days (shared journal)* lists today and earlier days with pain / exercises / skipped / medicines / steps; *Refresh* reads again; with the sheet off it says how to switch it on.
5. Switch the language of the break screens → the back-feel texts change language.

## 2.40.2 — Rehab card on top

1. Breaks page: the card *Rehab profile (shared sheet)* is right under the status block, before *Language of the break screens*; everything else is unchanged.

## 2.40.1 — local copy on another branch

1. Put the local copy on another branch (`git switch -c test-x` there), open Repositories → the row shows `local <version> on test-x`; hover → tooltip warns and names `git switch main`.
3. ⚙ of a repository → *Install command* → *Browse…* → pick a script in a subfolder → the field shows `cd /d "sub" && call "x.cmd"`; *Reinstall now* runs it. A script in the root gives just `call "x.cmd"`.
2. `git switch main` there → the text goes back to `local <version>` (after Scan again or an action on the row).

## 2.40.0 — Rehab profile, check-ins, notice corner

1. Update, open *Breaks*: the card *Rehab profile (shared sheet)* is there (from 2.40.2 near the top). Version shown is 2.40.0.
2. Tick *Use the shared rehab sheet*, enter the web-app address and secret (*Save secret*), *Sync now* → status says how many exercises were read; they appear in the exercise list as `rehab-…`.
3. *Presets* → *Rehab (from the sheet)* → *Use this preset*; *Test reminder* on the break shows the sheet exercises.
4. Check-ins: at 09:00 / 21:00 (or set a near time) a small card asks pain / feeling / medicines; *Send* and the snooze buttons work; the answer shows in the sheet journal.
5. *Corner for notices and check-ins*: pick another corner → the next notice appears there.
6. Without the rehab switch nothing of the above shows or runs.

## 2.39.0 — pull waits for the synced drive

1. Repositories page → *Automatic pull* card: the switch *Wait until a synced drive… has finished writing a clone* is on, quiet time 120 s.
2. Update a repository with a cloud copy on G: and a local copy (e.g. ZonePilot) when nothing changed for a while → pulls both at once, as before.
3. Right after the other PC pulled the same repository on G: (or touch a file in `G:\…\<repo>\.git\refs\heads`) → Update shows "Waiting for the drive to finish syncing the cloud copy…", then pulls when it is quiet (or after 3 minutes says *Skipped: drive still syncing* for the cloud copy and still updates the local copy).
4. Put a file named `HEAD (1)` in the cloud copy's `.git` → the cloud copy is skipped with "conflict copy"; delete the file → it pulls again.
5. Switch the setting off → pulls the cloud copy without waiting.

## 2.38.0 — ZonePilot split from the hub (needs ZonePilot 0.3.0)

1. Update DevPilot, open the hub. ZonePilot's options (right click on its row) start with *Split screens*, *Saved views and settings*, *End split*.
2. Left click on the ZonePilot row → the split overlay appears on every monitor (ZonePilot starts first if it was not running).
3. With ZonePilot pinned in the top bar: left click on its button → the overlay; right click → the options flyout.
4. Right click → *Saved views and settings* → ZonePilot's views window opens. *End split* → the divider lines and the cockpit go away.
5. *Tools & groups* → ZonePilot → untick *Left click* on *Split screens* → a left click starts ZonePilot again (no overlay). Tick it back.
6. Another tool (e.g. ScreenPilot): left click still starts it, right click still shows its options.

## 2.30.0 — Home exercises

1. Exercises: the five new lying / sit-to-stand exercises are listed and on, each with an animation preview that matches its description (ball on the knees pushed away; knees in and out on the ball; crossed ankle drawn up; straight leg raised; sit, stand, toes, heels, sit).
2. Presets: *At home (lying exercises)* → *Use this preset* → *Start now* on *Home exercises* → the overlay goes through the exercises with "Set 1 of 3" and rests.
3. Pelvic lift: steps mention the braced belly and back (only if you had not changed them).

## 2.29.0 — Desk exercises

1. Exercises: *Calf raise on a step*, *Toe and heel, alternating*, *Knee drive at a banister*, *Seated ball press* are listed and on. Preview: calf raise rises onto the toes, the knee drive lifts one knee with the trunk leaning slightly forward and hands on the rail, the ball press pushes the ball forward with straight arms.
2. Preset *My program* → *Use this preset* → *Exercise session* now ticks the knee drive, ball press and calf raise; *Start now* shows them in order with "Set 1 of 2".
3. Language Română → names, steps and the muscles line are translated.

## 2.28.0 — More exercises

1. Breaks > Exercises: *Bird dog*, *Dead bug*, *Hip hinge at the wall* are listed and on; *Lying face down, up on the elbows*, *Standing, leaning back* and *One knee to the chest* are off, with a note about the spine direction and a first line about the physiotherapist.
2. Untick *In my program* on *Heel raise* → it disappears from the reminders' exercise lists; start the exercise session → it is not there and the session is shorter. Tick it again → back, still ticked where it was.
3. Tick a neutral exercise on *Exercise session* → *Start now* → the figure matches: bird dog (opposite arm and leg level with the back), dead bug (arm overhead, opposite leg out), hip hinge (bottom back to the wall, back straight).
4. Language Română → the new names and steps are in Romanian, including the muscles line.

## 2.27.0 — Breaks, round 2

1. Breaks page > *Language of the break screens* → Română. The status line, the buttons of the notice card and the exercise names switch to Romanian; switch back → English. A text you edited yourself stays as you wrote it. The rest of DevPilot does not change.
2. Preset *My program* → *Use this preset*. *Start now* on *Exercise session* → the overlay shows "Seated heel raise with a ball", "Set 1 of 2", a moving figure (heels rise, a ball between the knees), then a rest, then set 2, then the wall wheel, then legs raised. The countdown matches the sum of sets and rests.
3. Exercise editor: pick another animation → the preview changes. Set *Sets* 3, *Rest* 10 → the session gets longer by itself.
4. Change *Change position* from 25 to 5 min after 10 min of work → the next notice comes within about 2 min, not after 25. *Start program from now* → no notice for a full interval.
5. Add a *Quiet period* covering the next 10 minutes → no notice meanwhile; a full interval after it ends the timers start again.
6. Outlook (classic) running with a meeting in 10 min: turn *Do not start a break during a meeting* on → the status says how many entries it read; a break due now waits until the meeting ends. Outlook closed → "Outlook is not running" and breaks run normally.
7. *Apps to close*: Teams listed, tick *Close the apps…* on *Exercise session* → at its start Teams closes, at its end (or after *Hold to skip*) Teams opens again. While in a call it is not closed. Close DevPilot during a break from Task Manager, start it again → Teams comes back.
8. History: postpone a notice with *+10 min* → a line "Postponed 10 min"; let a break run fully → "Completed"; start one and skip it or pause the reminders → "Skipped" / "Interrupted after N min", not "Completed".
9. Language Română + overlay: "Ține apăsat pentru a sări", "Exercițiul următor", "Seria 1 din 2" appear even though the rest of DevPilot is English.

## 2.26.0 — Breaks

1. DevPilot > *Breaks* → two suggested reminders (Change position 25/1, Movement break 50/8), the exercise library, your monitors. Turn *Break reminders* on → the status shows "Next: Change position in 25 min".
2. Set *Change position* to every 5 min → 3 min later a card appears bottom-right: "Change position in 2:00", *Start now*, *+5 min*, *+10 min*, *+15 min*, "You can still postpone 30 min". Typing in another window keeps working (the card never takes the focus).
3. Click *+15 min* twice → the third notice offers no postpone ("Postponed the maximum time"). When the time is up the overlay comes on the ticked screens with the countdown, the exercise and its steps.
4. Overlay: clicks do not reach the apps below; Alt+Tab to an app on a covered screen → the overlay takes the focus back within a second. A screen with Teams open stays free (untick *Leave free every screen where a call app has a window* → it is covered too).
5. *Hold to skip* → releasing early does nothing; holding 3 s ends the break and a balloon says it comes back in 20 min. The 4th skip of the day asks to type "skip".
6. Start a Teams/Zoom test call (microphone on) before a break → the notice says the break waits for the call, postponing has no limit; at the due time nothing covers the screens. End the call → 2 min later a new notice, then the break. During a running break, start a call on a free screen → the overlay goes away.
7. Step away from the PC for longer than a break (keep-awake on with Mouse nudge) → no break comes on your return; *Next* is a full interval away.
8. *Screens*: untick screen 2 → only the others are darkened; *Identify* shows 1, 2, 3 on the monitors.
9. Presets: pick *Return to work (frequent)* → *Use this preset* → three reminders (20/1, 45/10, water 60/1 as a card). Type a name → *Save current reminders as preset* → it appears with "(mine)".
10. Exercises: *Add exercise*, name it, set 90 s and two lines of steps → tick it on *Movement break* → *Start now* on that reminder → it shows in the overlay; *Next exercise* moves on.
11. Tray right-click → *Take a break now*, *Pause break reminders for 1 hour* → status "Paused until …"; *Resume* brings it back.
12. Set working hours to end in 2 minutes → after the end no notice comes; the status says "Outside working hours".

## 2.25.0 — Tool buttons in the top bar

1. Add ZonePilot from the preset → the hub's top bar shows its symbol before the keep-awake button, then a thin divider. Hover → its name and description.
2. Click it → its options open at once (Start or Stop, Configure…, layouts…), next to the hub; pick *Grid 2 x 2* → it runs.
3. Tools & groups > another tool > *Button in the hub's top bar* → a second button appears. Tick a third tool → still two buttons (the first two in hub order). Untick → the button goes away.
4. Hide the tool or its group → its button goes away. With no pinned tool there is no divider.
5. Narrowest hub width (Appearance): the title "DevPilot" and all buttons stay on one line.

## 2.24.0 — ZonePilot

1. Install ZonePilot with `scripts\install.cmd` in its repository. DevPilot > Tools & groups > *Add → Your known tools → ZonePilot* → no file dialog; the editor shows Path `%LOCALAPPDATA%\Programs\ZonePilot\ZonePilot.exe`, Arguments `start`, *Known tool: ZonePilot* with *Configure ZonePilot…*. The hub row shows the ZonePilot logo when the row shows logos.
2. Start it from the hub → no ZonePilot tray icon (DevPilot owns it); `ZonePilot status` in a terminal shows `managedByDevPilot: true` and `suppressed` with tray, keepawake, autostart. Switch the tool to *Keep the tool's own tray icon*, restart → ZonePilot's icon appears.
3. Hover the row → Configure…, Editor, Settings, Layouts (six), Reload settings, Stop, Settings file, Log folder. *Grid 2 x 2* → windows on the monitor snap to that layout; *Stop* → the row shows stopped.
4. *Configure…* → the hub closes and the main window shows the ZonePilot page with the current default layout, one row per monitor, the drag key and the hotkeys.
5. Change the default layout, set monitor 2 to *Focus*, drag key to *Ctrl*, editor hotkey to `Win+Alt+Z` → *Save and reload* → the message says saved, reloaded and "Per-monitor layouts applied (1)". Ctrl+drag shows zones; Win+Alt+Z opens the editor; `settings.json` still has your custom layouts, accent and excluded processes.
6. Type `Z` as a hotkey → red hint "Add Ctrl, Alt, Shift or Win…" and Save says "Not saved". Empty a hotkey → saved as switched off.
7. Set monitor 2 back to *Default layout* → Save → its entry is gone from `monitorLayouts` and it follows the default layout.
8. Stop ZonePilot, change something, Save → "ZonePilot is not running: it uses the new settings at its next start"; start it → the change is there.
9. Break `settings.json` (delete a brace) → Refresh → the page says it cannot be read and *Save and reload* is disabled; the file is untouched.

## 2.23.0 — Clone, other folder and sign-in

1. Repositories > *Clone from repository* on a row without a local copy > *Choose another folder…* → the folder dialog opens over the main window and DevPilot stays open. Cancel → nothing happens.
2. Same, pick an empty folder (or a folder with files: the clone goes into a sub-folder named after the repository) → the clone runs and the row shows "local <version>".
3. On a repository whose clone ends in "Sign-in failed" (AutoPilot): the question "git needs a sign-in… Open the window?" appears by itself → OK → a console window opens, a browser page may ask for the sign-in → the window shows the fetch and the clone, says "Done" and closes → the row pulls again by itself and shows "local <version>". The gear's *Local path* holds the folder.
3a. If the PC's git configuration names another account for the site (Full output ends with "could not read Password for 'https://<other account>@…'"): the message on the row names that account, and *Fix…* asks whether to use the repository owner's account for this repository only → *Yes* → sign in as that account in the browser → clone and pull work, also in the background afterwards. `git config --local --get-regexp credential` in the copy shows the saved account.
4. Same, but close the browser page or cancel the sign-in → the window stays open with git's error until a key is pressed; the row keeps *Fix…* and the Local path, so *Fix…* can be tried again.
5. A pull (not a clone) that ends in "Sign-in failed" → *Fix…* → OK → the window only fetches, closes, and the pull runs again.
6. Bottom of the Repositories page: the *Log* line shows the path of `devpilot.log`; *Show the file* opens the folder with the file selected. After a failed pull the file has a "git pull … AuthFailed" line followed by what git printed, with no user name or token in the addresses.

## 2.22.0 — Clone from repository

1. A repository whose gear has an empty *Local path* shows *Clone from repository* on the row. Click it → a menu lists your local drives (C first, then D, others), each with `<drive>\Dev\<name>` and free space; the synced drive is not listed. Nothing is cloned yet.
2. Pick a drive → the row shows "Pulling…", the folder gets the clone on the same branch, the gear's *Local path* now holds that folder and the row shows "local <version>".
3. Click it on another repository and choose *Choose another folder…* → an empty folder is cloned into directly; a folder with files gets a sub-folder named after the repository.
4. Pick a folder with files that is not a repository (or one that is not writable) → no clone, the message says why, *Local path* stays empty.
5. Type a *Local path* by hand (empty folder) → the button now clones straight there, without the menu.
6. Once cloned, the button disappears.

## 2.21.0 — Cloud and local copy

1. Repositories > gear on a Python tool (for example ScreenPilot) > *Local path* = an empty or new folder (e.g. `C:\Apps\ScreenPilot`) → the hint says the local copy is not cloned yet; the row shows "local not cloned".
2. ⋯ > *Clone the local copy* → the folder gets a clone on the same branch; the row shows "local <version>". Untracked files (a `.venv`, a local config) are not copied: create them there once (or run Install.bat in the local copy).
3. Point the DevPilot tool at the local copy (Tools & groups) → the gear's *Tools to close and start again* lists it as found by path.
4. *Update* → *Full output* shows the cloud copy pulled first, then the local copy; only the tool from the local copy is closed, installed and started again.
5. Make a tracked change in the cloud copy → *Update* → "The cloud copy was not pulled: skipped: local changes", the local copy is still installed, the row is marked skipped; *Fix…* sets aside only the cloud copy's change.
6. ⋯ > *Pull the cloud copy* / *Pull the local copy* → only that folder is pulled (the message starts with "cloud:" or "local:").
7. ⋯ > *Open a terminal here* → cmd opens in the local copy. *Local path* emptied → everything works on the single clone as before.
8. *Local path* = a folder with files that is not a repository → Pull reports "Not a repository" for the local copy and nothing is written there.

## 2.20.0 — Progress bar

1. Settings > *Back up now* → a thin line with "Making backup" shows at the top of the main window, then disappears when the backup is done.
2. Start a tool from the hub → the hub header shows a short line (hover for "Starting <tool>"); it disappears once the tool is started.
3. Repositories > *Pull* on several ticked repositories → the line fills step by step and the label reads "Pulling repositories · 3 of 7".
4. A repository command or *Update* → "<name> · <repo>" shows until it ends.
5. Two things at once (backup + pull) → the label shows the latest with "(+1)" and the line is animated, not a percentage.
6. Idle → no line anywhere.

## 2.19.1 — No more hidden sign-in timeouts

1. *Update* on AutoPilot_DCR (sign-in expired) → within seconds "Sign-in failed" (not "Timed out" after minutes), and no browser page opens by itself.
2. *Fix…* → OK opens a window; sign in there (the browser page may open now) → *Update* works.

## 2.19.0 — Fix… for local changes

1. A repository with a modified tracked file (for example the config a tool rewrites) → *Update* or *Pull* → skipped, and the row shows *Fix…* next to *Full output*.
2. *Fix…* lists the file(s). *Yes* → the pull runs, the file is back with your edits; *Full output* shows stash, pull, pop. For an Update, the tools close, install and start again.
3. Repeat with *No* → pull runs, `git stash list` in that folder shows the set-aside changes.
4. *Cancel* → nothing changes.

## 2.18.1 — Which file blocks a pull

1. A repository with a modified tracked file → *Pull* → "Skipped: local changes" and the message lists the file name(s); *Full output* shows the `git status` lines.

## 2.18.0 — Fix… for sign-in errors

Update before testing: DevPilot > Repositories > *Update* on the DevPilot row (DevPilot closes, installs and starts again); check v2.18.0 bottom-left under *Guide*.

1. A repository whose remote address has a user in it (`https://user@github.com/…`) with the hidden `git pull` command → it fails fast; the row shows *Full output* and *Fix…*.
2. *Fix…* → a dialog shows the address now and the new one without the user. *Yes* → the address changes and the action runs again; check with `git remote -v`. *Cancel* changes nothing.
3. *Fix…* → *No* (or on a repository without a user in the address) → a window opens and runs the command; sign in there; the next hidden run works.
4. *Full output* → long lines wrap, no horizontal scrolling.

## 2.17.2 — Output window, sign-in hint, and the 2.17.1 fixes

Update before testing: DevPilot > Repositories > *Update* on the DevPilot row (the installed 2.17.0 does the pull; then run `scripts\install.cmd` once if it did not install by itself), or exit from the tray → `git pull` → `scripts\install.cmd`. Running version: Settings page, bottom-left under *Guide*.

1. Hub panel → a row with a message shows a *Full output* button; click it (or the message) → a window opens on top of the panel with the whole text, *Copy all* works.
2. A hidden `git pull` command on a repository that needs a sign-in → fails within seconds; the output ends with the hint to run it *In a window*.
3. The same command with *In a window* → the console opens; when the pull brings a new version the row's version changes within a few seconds.
4. *Pull* or *Pull selected* on the DevPilot repository with a new version on GitHub → DevPilot closes, the install window runs, the new version starts. Nothing new → nothing happens.
5. Automatic pull (schedule) on DevPilot's repository → only pulls; DevPilot is not restarted.

## 2.17.0 — Full output, linked tools, DevPilot updates itself

Update before testing: exit DevPilot from the tray → `git checkout main` + `git pull` in the DevPilot folder → `scripts\install.cmd` → start DevPilot. (After this version the Update button on the DevPilot row does these steps itself.)

1. Run *git pull* or *Update* on a row → click the grey message under it → a window opens with the full text (`$ git pull --ff-only` and what git printed; for Update also the install output). *Copy all* works.
2. A repository whose tool starts through a shortcut (so only *git pull* was offered): open its gear → under *Tools to close and start again* tick the tool → the button becomes *Update*. With the tool running and something new on GitHub → the tool closes, installs, starts again.
3. Gear > the same list shows tools found by path ticked and greyed.
4. DevPilot repository: the row now offers *Update*. Push a new version, click it → DevPilot closes, a console window builds and installs, DevPilot starts again with the new version (check the version on the Repositories page and, if start with Windows was on, that it still is).
5. *Update* on DevPilot with nothing new → "Already up to date", DevPilot stays open.

## 2.16.0 — Version of each repository

Update before testing: exit DevPilot from the tray → `git checkout main` + `git pull` in the DevPilot folder → `scripts\install.cmd` (or `scripts\install.ps1`) to rebuild → start DevPilot.

1. DevPilot > Repositories → each row shows the version next to the branch (DevPilot `2.16.0`, ScreenPilot its `__version__`); hover it → "Version … from <file> · commit …".
2. Hub > sync button → the panel shows the same versions.
3. A repository without a version file → the row shows a 7-character commit instead.
4. Bump the version of a tool on the other PC (or on GitHub), push, then *Update* (or *Pull*) on that row → the result reads "old → new · … files changed", the version on the row changes, and the notification shows the same line.
5. Push a change that does not touch the version, then *Pull* → "x.y.z (unchanged) · …".
6. *Update* when nothing is new → "Already up to date (x.y.z). Nothing was closed or installed."; *Reinstall now* → the result starts with "Version: x.y.z".

## 2.15.0 — Update (pull, close, install, start again)

Update before testing: exit DevPilot from the tray → `git checkout main` + `git pull` in the DevPilot folder → `scripts\install.cmd` (or `scripts\install.ps1`) to rebuild → start DevPilot.

1. DevPilot > Repositories > open the gear of a Python repository that has `Install.bat` (for example ScreenPilot) → the text under *Update* names the install script and the tools that will be closed.
2. Same for a C# repository without an install script → it says `dotnet build <solution> -c Release`.
3. Hub panel → that repository's button reads *Update*. Click it with the tool running and nothing new on GitHub → "Already up to date", the tool stays open.
4. Push a small change to that repository from the other PC (or commit on GitHub), click *Update* → the row shows "Closing …", "Installing…", "Starting …"; the tool closes, reinstalls and starts again; a notification says done; no console window appears.
5. Make the install fail (rename `Install.bat` temporarily, or type a wrong *Install command* in the gear) and update again → the result says failed with the last lines of output, and the tool stays closed.
6. Change a tracked file in the repository without committing → *Update* → "Skipped: local changes", nothing is closed.
7. Gear > *Close the running tools…* off → Update installs without touching the running tool.
8. A tool with auto-restart on: use *Stop* in the hub → it stays stopped (it is not started again by the monitor).
9. *Reinstall now* → closes, installs, starts again without a pull.
10. (Changed in 2.17.0: DevPilot's own repository now updates itself.)


## 2.14.0 — Repositories panel and commands

Update before testing: exit DevPilot from the tray → `git checkout main` + `git pull` in the DevPilot folder → `scripts\install.cmd` (or `scripts\install.ps1`) to rebuild → start DevPilot.

1. Hub → the sync button in the header → a panel opens with your repositories, a tick each; the number found and the selection are in the header line.
2. Panel → *Pull selected* → each row shows a result as it finishes; no console window appears; a summary notification at the end.
3. DevPilot > Repositories > gear on a repository > *Add command* → name `Hello`, command `echo hello & ping -n 3 127.0.0.1 > nul`, leave *In a window* off → the row button now reads *Run…* (pull plus a command).
4. Panel → that row's button → a menu with two buttons (git pull, Hello). Click *Hello* → the row says "Running Hello…", then "Done" with `hello`-style output below it, and a notification.
5. Add a command `Fail` = `echo oops & exit /b 3` → run it → the row shows "Failed (exit code 3)" in red with `oops`, a notification says failed; no window to close.
6. Add a command `Win` = `echo shown here & dir`, tick *In a window* → run it → a console opens and stays open after it ends.
7. On a repository: switch off *Offer git pull*, delete all commands but one → the row button shows that command's name and runs it directly without a menu.
8. Start a long command (`ping -n 30 127.0.0.1 > nul`) → while it runs press *Pull selected* → that repository says "Skipped: command running", the others pull.
9. Restart DevPilot → the commands are still there.


## 2.13.0 — Pull repositories

Update before testing: exit DevPilot from the tray → `git checkout main` + `git pull` in the DevPilot folder → `scripts\install.cmd` (or `scripts\install.ps1`) to rebuild → start DevPilot.

1. DevPilot > **Repositories** > *Browse…* → pick your Dev folder → your clones appear with their branch; the line under the title says how many were found.
2. Untick one repository → close and reopen DevPilot → it is still unticked.
3. Hub → sync button in the header → a notification "Pulling repositories…", then a summary; the page shows a result and a coloured dot for each repository.
4. In one repository change a tracked file without committing → *Pull* on its row → "Skipped: local changes"; the file is unchanged.
5. Tray right-click > *Pull repositories* → same summary as step 3.
6. *Automatic pull* = "Once, when DevPilot starts" → restart DevPilot → about 30 s later the repositories are pulled (no notification if everything was up to date and the quiet option is on).
7. A repository on another branch with no remote branch → "Skipped: no upstream".
8. Disconnect the network → *Pull selected* → "Remote unreachable", DevPilot stays responsive.

## 2.31.0 - pain log
1. Breaks page > *How does your back feel?* > tap 3 → "Saved". Tap 7 → the day line shows 2 notes, average 5, highest 7.
2. Restart DevPilot → the day line is still there.
3. Switch break language to Romanian → card texts change.
4. The warning-signs card is always visible and its text does not change with settings.
5. Calendar: switch *Outlook calendar* off and on three times quickly → no error in the log.

## 2.32.0
1. Breaks > Exercises: *Straight leg raised with a strap* shows both calves on the ball; *Ankle over the knee* mentions rolling the ball. Romanian too.
2. Heel slides, clamshell and side bridge are listed (none animated) and can be switched in/out of the program.
3. A text you edited yourself is not overwritten after the update.

## 2.33.0
1. Breaks > Exercises: *Heel slides* and *Side bridge from the knees* show an animation; the clamshell does not.
2. Heel slides: one heel slides out until straight, back, then the other; the figure's back stays still.
3. Side bridge: hips rise until shoulders, hips and knees line up; check it looks like the real exercise.

## 2.34.0
1. Breaks > Exercises: every built-in exercise shows an animation in the break screen (Start now on a reminder).
2. *Change position* has only *Stand and reset posture* ticked; *Movement break* has walk, hip hinge, toe and heel, wall wheel.
3. Lock the PC (Win+L) with a notice showing → it disappears; unlock after a minute → no break starts at once, timers continue.
4. Lock for longer than a break (e.g. 10 min), unlock → the next break is a full interval away.
5. Win+L while a break overlay runs → it closes; nothing pops up on the lock screen.

## 2.35.0
Needs ZonePilot 0.2.0 or newer (install it with `scripts\install.cmd` from its repository), running.
1. ZonePilot page > *Workspaces* > *New workspace*: two app rows appear. Open two programs (e.g. Notepad and Calculator), *Refresh app list*, pick them, zones 1 and 2, layout *Left / right* → *Arrange now*. Both windows jump to the two halves.
2. Close one program, press *Arrange now* again → the message names the program that is not running; the other one is still placed.
3. Save and reload, restart DevPilot → the workspace is still there. Hub > ZonePilot options > *Workspaces* lists it; clicking it arranges the screen.
4. Rename the workspace and save → the hub option shows the new name; delete it → the option disappears.
5. Two monitors: set *Monitor* to 2 → windows go to monitor 2's zones.

## 2.35.0
1. Run a break with *Start now* on each reminder: every exercise shows a moving figure (except the side-lying clamshell).
2. With the break language set to Romanian, no English text appears on the break screen or in the exercise list.
3. Look at the new animations: toe and heel, drink water, shoulder rolls, desk calf raise; report any that look wrong.

## 2.36.0
1. Breaks > *Animation preview*: pick several exercises; the figure moves and the steps show under it.
2. Pick *Side-lying clamshell*: the note says it has no animation.
3. Add a custom exercise and give it an animation; it appears in the preview list.

## 2.36.1
1. Breaks > *Animation preview*: the figure is visible in both the light and the dark theme.
2. The break screen (*Start now*) still shows a white figure on the dark overlay.

## 2.37.0
1. Breaks > a reminder > *Test reminder*: the notice card appears with a countdown; *Start now* (or waiting) opens the overlay with the first exercise.
2. Press *Test reminder* again after it ended: the next exercise of the list is shown.
3. The history does not show the test runs.
4. Outside work time or with reminders off, the button says it only works inside work time.

## 2.37.2
1. Open Breaks, scroll through the exercises, leave and come back: every exercise still shows its animation in the preview (the line under the steps shows an animation id).
2. Pick *(none)* for one exercise on purpose: it stays none after a restart.

## 2.44.0
1. Rehab > *Sync now*, then Breaks: the card *Rehab exercises in the breaks* lists the desk/chair exercises with switches.
2. Set the two intervals, switch one exercise off, press *Use the rehab programme now*: the reminders list shows *Change position* and *Rehab break* with those intervals, and the switched-off exercise is not in the break.
3. Finish a rehab break: the next one shows other exercises. During a call it waits.

## 2.45.0
1. Rehab > card *Today*: it lists today's medicine doses and the physio package; ones already ticked on the phone show as taken/done.
2. Press *Done* on a medicine and *Partly* on an exercise: the line shows the state; after *Refresh* it is still there, and the rows appear in the Sheet like the phone's.
3. Offline: the tick still shows and is sent later.

## 2.46.0
1. After a Sync, Rehab > *Exercises in the breaks*: if general exercises repeat a sheet exercise, a line lists them; the button switches them off in the Breaks library.

## 2.47.0
1. Rehab > *Summaries* > *Ask for today's summary*: status says asked; after a few minutes *Refresh* shows the summary written by the sheet.
2. Rehab > *New exercise*: fill name, how, desk; *Add to the sheet*, then *Sync now*: it appears under *Exercises in the breaks* if it is for the desk, and in the phone app as extra.
