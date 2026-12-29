# DevPilot — notes for Claude

Reguli generale (v1.1; textul complet: repo `dev-framework`, GLOBAL_RULES.md):
- Răspunde în română, scurt; rezultatul primul; spune ce nu ai putut verifica.
- Lucrează în etape mici: citește doar ce trebuie (caută, apoi deschide porțiunea), scrie doar funcțiile modificate, plan de 3–5 rânduri înainte de schimbări mari.
- După fiecare etapă rulează testele proiectului și notează în CHANGELOG.md.
- Parolele și cheile stau în keyring sau variabile de mediu; documentația vizibilă omite numele angajatorului, e-mailurile de firmă, ID-urile și numerele interne.
- Aplicații Windows: Python cu `pythonw`, tray, fără `.exe`; respectă DevPilot (`DEVPILOT_MANAGED`, `DEVPILOT_SUPPRESS`).
- Git: GitHub e sursa de adevăr; un singur laptop o dată; commit și push înainte de schimbarea laptopului; lasă Drive să termine sincronizarea.

Windows hub (C# WPF, .NET 8) that starts, groups and controls the user's other tools from one tray icon.

## Commands
- Build: `dotnet build DevPilot.sln -c Release`
- Tests: `dotnet test DevPilot.Tests` (xUnit; WPF/Windows only — on Linux rely on GitHub Actions)
- Install on a PC: `scripts\install.ps1 -StartWithWindows`, or `scripts\install.cmd` where PowerShell scripts are blocked
- Version: `<Version>` in `DevPilot.UI/DevPilot.UI.csproj` (bump on every release)

## Map
- `DevPilot.Models` — config and tool models
- `DevPilot.Core` — logic without Windows UI: Config, Backup, Hub, Folders, Launch, Presets, Detection (project folder scan), Repos (git clone scan + fast-forward pull), Guard (egress policy, scanner, approval gate, monitor logic), Help (editor texts), Integrations (ZonePilot settings.json + CLI for its Configure page), Breaks (ergonomic reminders: scheduler, postpone cap, call detection, exercise plan, log), Rehab (sheet gateway interface, exercise sync, journal outbox for the Breaks rehab profile), KeepAwake, Startup, Typer
- `DevPilot.Infrastructure` — Windows services: config store, launcher, process monitor, keep-awake, startup manager, hotkeys
- `DevPilot.UI` — WPF: tray hub, flyouts, main window pages (Views / ViewModels / Themes)
- `docs/INSTALL.md`, `docs/TYPER.md`, `docs/INTEGRATION.md` (how a tool becomes DevPilot-aware, incl. the `network` block), `docs/GUARD.md` (Egress Guard), `docs/REPOS.md` (Pull repositories), `docs/BREAKS.md` (Breaks)
- Config: `%APPDATA%\DevPilot\config.json` (restored logos in `logos\`, backups default to `Documents\DevPilot Backups`, logic in `Core/Backup`); log: `%LOCALAPPDATA%\DevPilot\logs\devpilot.log`; hub logo cache: `%LOCALAPPDATA%\DevPilot\logo-cache` (disposable)

## Rules
- DevPilot is the single owner of keep-awake and start-with-Windows. Managed tools get `DEVPILOT_MANAGED=1` and `DEVPILOT_SUPPRESS=tray,keepawake,autostart`; never break a tool that runs without DevPilot.
- Tools describe their options in an optional `devpilot.tool.json` (see INTEGRATION.md). Keep the format backward compatible: ScreenPilot, AutoMailCAT, AutoTemplates and ZonePilot already ship one. Action kind `Page` opens a DevPilot page (only `zonepilot`), routed through `IPageOpener`, deferred until the flyout is gone. An action with `primary` (or the manifest's `primaryArguments`) takes the left click on the hub row / top-bar button (`Core/Hub/ToolClick`); the right click then shows the options.
- Egress Guard: findings, logs and exports never contain matched text or deny terms; `policy.local.json` (`%APPDATA%\DevPilot\`) stays machine-local and uncommitted; fail open in monitor mode.
- Settings over special cases: groups, colours, symbols and sizes are configurable, nothing hardcoded per tool (ScreenPilot's spotlight card is the only deliberate exception).
- Keep logic in Core so it stays testable without WPF.
- Update on DevPilot's own repo hands over to `scripts\install.cmd` in its own window, then exits. Pull repositories: never merge, rebase or reset on their own (the *Repair…* menu offers a reset to origin, only after a click and a confirmation, keeping local commits on a backup branch); never stash on its own, skip dirty repos (only *Fix…*, after the user chose, stashes and restores). git runs hidden with `LC_ALL=C` so its output can be classified. Repository commands run through `cmd.exe` in the clone; a command and a pull never run on one repository at once.
- A dialog is never opened from inside a menu or flyout that closes on losing focus (it becomes the dialog's owner and its close kills the process): defer it until the menu is gone and give it the main window as owner. git never asks in a hidden run; a sign-in happens only in the visible window of *Fix…* (`RepoSignIn`).
- Breaks: never force a break during a call (mic/camera in use), never lock the user out (skip is always possible, only harder), keep-awake nudges must not count as user input; exercise texts stay generic, no personal health details anywhere in the repo. Texts the break screens show go through `BreakText` (own language setting), never hardcoded; closing apps is opt-in per reminder and never during a call or meeting.
- Test steps per version live in `TESTING.md`.
- `v1-legacy` is the old version; `ci-shots` holds CI UI screenshots. Work on `main` or a feature branch + PR.
- Code, comments, commits and docs in English; replies to the user in Romanian, short.
- Visible docs: never the employer's name, company e-mails, internal IDs or numbers.

## Shared context
Project overview and open bugs/changes live in two Google Docs: **PROIECTE_CONTEXT (live)** and **MODIFICARI_PROIECTE (live)** — read only the DevPilot section. Remove items from MODIFICARI once implemented and confirmed.

## Keep this file current
Update it in the same commit when: build/test/install commands change, a project or folder is added/moved, the integration contract (env vars, `devpilot.tool.json`) changes, or a bug teaches a rule worth remembering. Not for ordinary features. Keep it under ~60 lines.
