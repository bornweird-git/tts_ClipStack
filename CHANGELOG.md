# Version history

Versions are `{major}.{months}.{days}`, counted from the day ClipStack was started (2026-12-15): whole months
since then, then the days left over. A version built on 2027-01-20 is 1.1.5. The major number goes up for big
changes.

## 1.0.8 — 2026-12-23

- **Fixed:** the Recent menu dropped the first underscore of an item, so `my_file_name` showed as
  `myfile_name`. The copy itself was always stored and pasted correctly.

## 1.0.2 — 2026-12-17

- **Type an item instead of pasting it:** in the history, ⌘T / Ctrl+T types the selected item into the app in
  front one key at a time, for remote desktop (RDP) sessions and other places paste doesn't work. Up to 255
  characters; uses a US keyboard layout. The clipboard isn't changed.
- **The history opens on the screen you're working on** (the one with the mouse pointer) instead of the main
  screen.
- **The shortcut starts by itself once macOS allows it.** Before, if ClipStack started before it had the
  Accessibility permission, the shortcut stayed off until ClipStack was restarted, and ⌘⇧V reached the app in
  front instead.
- **Help:** a short guide to the keys and common problems, from Help in the menu bar / tray menu, the Help
  button in Settings, or ⌘/ / Ctrl+/ in the history.
- Settings lists the keys used in the history, shows the version and links to this page. The permission message
  explains what to do when macOS doesn't recognise a new version.
- **New forest-green icon:** a gradient from sunlit moss to deep pine in place of the blue. The Windows tray
  icon is light green to match.
- The macOS build also makes a `.dmg` to install from.
- MIT license.

## 1.0.0 — 2026-12-15

First version. Menu bar (macOS) and system tray (Windows) app that keeps 1 to 1000 text copies (default 50).
⌘⇧V / Ctrl+Shift+V opens a searchable list: copy, quick copy 1–9, pin and delete. Pause Recording, Clear
History, skips password-manager copies, optional paste into the app in front, start at login.
