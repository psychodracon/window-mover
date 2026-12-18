# Glossary

Domain terms for window-mover. Code names that differ are given in brackets.

**Rule** [`Rule`, UI: "handle" / "zaczep"]: a saved instruction that picks windows by its criteria and
moves, resizes or restyles them, or sends meeting hotkeys to them. The list is `RuleList`, saved in
`data.dat` as a versioned `RuleFile`.

**Criterion**: one text a rule compares against a window: the title (with a compare mode: equals,
begins with, ends with, contains), the class (must be equal) or the process path (must contain it).
An empty or unticked criterion is not checked. A rule has criteria for the window and, optionally,
for its parent. Matching lives in `RuleMatcher`.

**Snapshot**: every visible top-level window at one moment, as plain `Window` records with their
parent. Taken by `Desktop`, which is also the only module that moves and restyles windows.

**Top-level window**: a window with no parent window. Rules match only top-level windows; an app
built on WebView2, Electron or CEF shows its content in a child window inside one.

**Positioning pass**: one run of all active rules over a snapshot, on the timer or from the
**Set positions** button; only one runs at a time (`TimerManager`). Split into a **plan**
(`Positioning.Plan`: rules + snapshot → window changes, plain data) and applying it.

**Window change** [`WindowChange`]: what a pass changes on one window: new bounds, removing borders,
making it always-on-top. Several matching rules merge into one change: later rules win for bounds,
flags add up. Anything the window already has is left out.

**Meeting hotkey** [`MeetingHotkeys`, `HotkeyType`]: a global key combination (mute, sound, camera,
set in Settings) that makes every active rule with that toggle ticked send the app's own shortcut
to its first matching window, then gives focus back. Global hotkeys pause while a key combination
is being recorded (`HotkeyRecorders`).
