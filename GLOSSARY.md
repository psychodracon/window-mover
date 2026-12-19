# Glossary

Domain terms for window-mover. Code names that differ are given in brackets.

**Rule** [`Rule`, Polish UI: "reguła"]: a saved instruction that picks windows by its criteria and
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

**Positioning pass**: one run of the active rules over a snapshot. Only one runs at a time, and
`PositioningScheduler` decides when. Split into a **plan** (`Positioning.Plan`: rules + snapshot →
window changes, plain data) and applying it. A pass is one of two kinds [`PassKind`]:

- **Once**: each rule applies to a window only the first time the window matches it, when the
  window shows or its title changes (`WindowEvents`). A rule that is new, edited, or switched off and
  on again counts as not yet applied. A window that closes or hides is forgotten. Once passes run at
  startup, when windows appear, and when Settings closes.
- **Enforce**: every matching rule applies again, putting back windows that were moved. Runs from the
  **Set positions** button, and on a timer only if **Check positions periodically** is ticked.

**Always on top**: holds while an active rule that asks for it matches the window, in passes of
both kinds. When no rule asks for it any more (unticked, rule switched off or deleted), it is
released, but only on windows the app made always-on-top itself.

**Window change** [`WindowChange`]: what a pass changes on one window: new bounds, removing borders,
setting or releasing always-on-top. Several matching rules merge into one change: later rules win for bounds,
flags add up. Anything the window already has is left out.

**Meeting hotkey** [`MeetingHotkeys`, `HotkeyType`]: a global key combination (mute, sound, camera,
set in Settings) that makes every active rule with that toggle ticked send the app's own shortcut
to its first matching window, then gives focus back. Global hotkeys pause while a key combination
is being recorded (`HotkeyRecorders`).
