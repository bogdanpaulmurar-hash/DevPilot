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

Apps whose microphone use is not a call (dictation, recorders) can be listed and are ignored. Calendar integration
(scheduled meetings) is planned separately.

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

## Log

`%LOCALAPPDATA%\DevPilot\breaks.jsonl`, one JSON line per event (time, reminder name, outcome, minutes): completed,
idle (time away), postponed, deferred (call), skipped. Used for the daily summary and the skip allowance; nothing else
is stored.
