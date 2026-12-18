# Glossary

Domain terms for window-mover. Code names that differ are given in brackets.

**Rule** [`WindowHandler`, UI: "handle" / "zaczep"]: a saved instruction that picks windows by its
criteria and moves, resizes or restyles them, or sends meeting hotkeys to them. The class keeps its
old name because saved rules (`data.dat`) are deserialized into it.

**Criterion**: one text a rule compares against a window: the title (with a compare mode: equals,
begins with, ends with, contains), the class (must be equal) or the process path (must contain it).
An empty or unticked criterion is not checked. A rule has criteria for the window and, optionally,
for its parent. Matching lives in `RuleMatcher`.

**Snapshot**: every visible top-level window at one moment, as plain `Window` records with their
parent. Taken by `Desktop`, which is also the only module that moves and restyles windows.

**Top-level window**: a window with no parent window. Rules match only top-level windows; an app
built on WebView2, Electron or CEF shows its content in a child window inside one.
