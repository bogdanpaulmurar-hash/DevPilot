# Making a tool DevPilot-aware

DevPilot starts every managed tool with these environment variables:

| Variable | Value | Meaning |
|---|---|---|
| `DEVPILOT_MANAGED` | `1` | The tool was started by DevPilot. |
| `DEVPILOT_SUPPRESS` | e.g. `tray,keepawake,autostart` | Features DevPilot owns; the tool should not run its own version. |
| `DEVPILOT_TOOL_ID` | short id | The tool's id in DevPilot (for logs). |
| `DEVPILOT_VERSION` | e.g. `2.0.0` | DevPilot version. |

The list in `DEVPILOT_SUPPRESS` follows the tool's settings in DevPilot:

- `tray` — the tool lives in the DevPilot hub (or gets a DevPilot-drawn icon): **do not create your own tray icon**.
- `keepawake` — **do not** call `SetThreadExecutionState`, move the mouse or press keys to keep the PC awake.
- `autostart` — **do not** write or re-sync your `HKCU\...\Run` entry or Startup-folder shortcut.

Nothing changes when a tool is started any other way, so the tool keeps working on its own.

## Python

```python
import os

_SUPPRESSED = {p.strip().lower() for p in os.environ.get("DEVPILOT_SUPPRESS", "").split(",") if p.strip()}
MANAGED_BY_DEVPILOT = os.environ.get("DEVPILOT_MANAGED") == "1"


def devpilot_owns(feature: str) -> bool:
    """True when DevPilot started this process and owns `feature` ("tray", "keepawake", "autostart")."""
    return MANAGED_BY_DEVPILOT and feature in _SUPPRESSED


# tray
if not devpilot_owns("tray"):
    start_tray_icon()

# keep-awake (e.g. FocusPilot: settings "keep_awake")
if settings.get("keep_awake", True) and not devpilot_owns("keepawake"):
    enable_keep_awake()

# start with Windows (e.g. ScreenPilot re-syncs its Run entry at every start)
if not devpilot_owns("autostart"):
    autostart.sync_from_settings()
```

A tool without a window that hides its tray icon is reachable only through DevPilot, so make sure its useful options are reachable from the command line (see below), or keep `tray` out of the suppression by choosing *Keep the tool's own tray icon* in DevPilot.

## C#

```csharp
static bool DevPilotOwns(string feature) =>
    Environment.GetEnvironmentVariable("DEVPILOT_MANAGED") == "1" &&
    (Environment.GetEnvironmentVariable("DEVPILOT_SUPPRESS") ?? string.Empty)
        .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Contains(feature, StringComparer.OrdinalIgnoreCase);
```

## Options in the hub

When you hover a tool, DevPilot shows its *actions*. Each action is one of:

| Kind | What it runs |
|---|---|
| `Arguments` | The tool's own program / script / module with these arguments (e.g. `capture window`). |
| `Command` | Any program (`value`) with `arguments`. |
| `Url` | A web page — ideal for tools with a local web UI (regTester). |
| `Folder` / `File` | Opens a folder or a file. |
| `Page` | Opens one of DevPilot's own pages for the tool (`value` = page key). Today only `zonepilot`. |
| `Separator` | A divider. |

### Left click and right click

A left click on a tool (its hub row, or its button in the hub's top bar) starts the tool, and a right click shows its actions. A tool can instead give the left click to one action: mark it `"primary": true` (or tick *Left click* on the action in *Tools & groups*). Then the left click runs that action (ZonePilot: `split`, which draws the split overlay) and the right click shows the actions, also on the top-bar button. Only the first primary action counts.

`value` and `arguments` may use `{ToolDir}`, `{Home}`, `{Pictures}`, `{Documents}`, `{Desktop}`, `{AppData}`, `{LocalAppData}` and `%VARIABLES%`.

### Python tools in their own virtual environment

A tool installed in a private venv (ScreenPilot's `scripts\install.ps1` uses
`%LOCALAPPDATA%\ScreenPilot\venv`) is not importable by the Python on `PATH`:
`pythonw -m tool` would stop at once with `No module named …`. Set the tool's
**Interpreter** to the venv's `pythonw.exe`; presets list known locations and
DevPilot uses the first that exists when the field is empty. Windowless Python
starts are watched for 2.5 s: if the process ends with an error, its last stderr
line is shown instead of a silent failure.

Windows does not let one program read another program's tray menu, so options that exist only inside a running tool (a Qt/pystray menu) need a command-line entry point. The simplest pattern: a single-instance tool accepts `--action <id>` and forwards it to the running instance (local socket / named pipe), then exits.

## `devpilot.tool.json`

A tool can describe itself. Put `devpilot.tool.json` in the tool's folder (or its parent, for `src` layouts); DevPilot reads it when you pick the tool's file, or with **From devpilot.tool.json** in the editor.

```json
{
  "name": "My Tool",
  "description": "What it does",
  "glyph": "E8A7",
  "icon": "assets/logo.png",
  "pythonModule": "",
  "arguments": "",
  "autoStartArguments": "--minimized",
  "noTrayArguments": "--no-tray",
  "processMatch": "mytool.pyw",
  "healthUrl": "http://127.0.0.1:8765/",
  "primaryArguments": "",
  "actions": [
    { "label": "Open", "glyph": "E774", "kind": "Url", "value": "http://127.0.0.1:8765/" },
    { "label": "Export now", "kind": "Arguments", "arguments": "--action export", "section": "Tasks", "featured": true },
    { "kind": "Separator" },
    { "label": "Data folder", "kind": "Folder", "value": "{LocalAppData}\\MyTool" }
  ]
}
```

`glyph` is a Segoe Fluent / MDL2 code point (`E722`) or any character. All fields are optional.

`primaryArguments` gives the left click to the `Arguments` action with these arguments (one is added at the top if none matches); an action with `"primary": true` does the same and wins. Without either, the left click starts the tool as before. Older DevPilot versions ignore both fields.

`icon` is the tool's logo for the hub (and for its separate tray icon): a `.png`, `.ico`, `.jpg`, `.bmp`, or an `.exe` / `.dll` to take the icon from. A relative path starts from the manifest's folder. A square PNG of 64 px or more (or an `.ico` with a 256 px frame) stays sharp at every display scale. The logo shows when the row's *Show in the hub* mode (or the hub-wide *Rows show* setting) includes the logo; otherwise the symbol stays.

### Logos in the hub

Where a row's logo comes from, first match wins:

1. the file chosen under *Tools & groups > Look in the hub > Logo*;
2. the `icon` of the tool's `devpilot.tool.json`;
3. the icon of what the entry opens, for programs (`.exe`, `.lnk`) and documents only. Scripts, folders and links would all get the same generic icon, so they need 1 or 2.

Each logo is read once, scaled to a 64 px PNG and cached in `%LOCALAPPDATA%\DevPilot\logo-cache` (safe to delete; it is rebuilt). A changed file is picked up automatically. Loading happens in the background with a short timeout, so a slow or offline drive never delays the hub: the row keeps its symbol.

## Current state of your tools

| Tool | Reads `DEVPILOT_SUPPRESS` | Notes |
|---|---|---|
| regTester | via `--no-tray` | All tray options are URLs, so they work 1:1 from the hub. |
| ScreenPilot | yes (0.7.1+) | Options use `action <id>`, forwarded to the running app (it starts when needed); no own tray icon / autostart re-sync when DevPilot owns them; ships `devpilot.tool.json`. Runs from its private venv: DevPilot uses `%LOCALAPPDATA%\ScreenPilot\venv\Scripts\pythonw.exe` when *Interpreter* is empty. |
| FocusPilot | not yet | Keep-awake is on by default and it registers its own autostart; needs the checks above. |
| NexusX | not yet | Needs the tray check; `--minimized` already exists. |
| AutoPilot DC | — | Keeps the PC awake only while a flow runs: no conflict. |
| ZonePilot | yes | Preset *ZonePilot*: `ZonePilot.exe` from `%LOCALAPPDATA%\Programs\ZonePilot` (no file dialog when it is installed there), `start` / `start --autostart`, `--no-tray` when DevPilot owns the tray, process match `ZonePilot`, the options of its `devpilot.tool.json` (Split screens, Saved views and settings, End split, Layout editor, Settings, layouts, Reload, Stop, settings file, log folder) plus *Configure…*. Its logo comes from the manifest next to the exe. A left click (row or top-bar button) runs *Split screens* (`split`, needs ZonePilot 0.3.0+), a right click shows the options; entries saved by older DevPilot versions get the three split actions on update. It also gets a button in the hub's top bar (*Button in the hub's top bar*, at most two tools). Never keeps the PC awake. |

### ZonePilot: Configure page

*Configure…* (hub option, or *Configure ZonePilot…* in the tool editor) opens a DevPilot page for `%APPDATA%\ZonePilot\settings.json`:

- default layout, drag on/off and the key to hold (`Shift`, `Ctrl`, `Alt`, `None`), hotkeys on/off and each hotkey (checked with ZonePilot's rules; empty switches one off);
- one layout per monitor, or *Default layout*. Monitors and layouts (with custom ones) come from `ZonePilot layouts`.

*Save and reload* reads the file again, changes only those fields (other keys, comments aside, stay), writes it atomically and runs `ZonePilot reload`; then each changed monitor gets `ZonePilot apply <layout> --monitor <n>` (after the reload, so the running app does not write its older copy over the file). A monitor set back to *Default layout* loses its `monitorLayouts` entry in the file. When ZonePilot is not running, the file is still saved and `apply` stores the layout for its next start. An unreadable `settings.json` is never overwritten.

#### Workspaces

The same page manages ZonePilot's `workspaces` (needs ZonePilot 0.2.0+): `{ id, name, layoutId, monitor, entries: [{ process, titleContains, zone }] }`. *Save and reload* writes the list (other keys stay), reloads, and regenerates the actions of section *Workspaces* on the ZonePilot entry (`workspace "<name>"`, before the *Control* section; other actions are never touched). *Arrange now* saves, then runs `ZonePilot workspace "<name>"`; programs that are not running are reported in its answer, not treated as errors.

Until a tool reads the variables, its own tray icon stays (Windows 11 can hide it in the overflow area) and DevPilot's *Startup & conflicts* page removes its autostart entry again whenever the tool re-creates it.

## Network declaration (Egress Guard)

A tool can list where it connects, in an optional `network` block of `devpilot.tool.json`. It is backward compatible: older readers ignore it, and a tool without it is only logged by the Egress Guard (see GUARD.md).

```json
{
  "network": {
    "allowedHosts": ["api.example.org", "*.cdn.example.org"],
    "ports": [443],
    "allowNone": false
  }
}
```

- `allowedHosts`: exact names, or `*.` wildcards that match subdomains only.
- `ports`: optional; empty means any port on an allowed host.
- `allowNone: true`: the tool needs no external access; any non-loopback connection is a violation.
- Leave the block out when unknown. Do not guess.
