# ClipStack

A small clipboard history app for macOS and Windows. It sits in the menu bar (macOS) or system tray
(Windows), remembers the text you copy, and lets you choose how many copies to keep.

## Using it

| | macOS | Windows |
|---|---|---|
| Open history | ⌘⇧V (the letter can be changed) | Ctrl+Shift+V, or left-click the tray icon |
| Copy the selected item | ↵ | Enter |
| Type the selected item | ⌘T | Ctrl+T |
| Quick copy item 1–9 | ⌘1 … ⌘9 | Ctrl+1 … Ctrl+9 |
| Pin / unpin | ⌘P | Ctrl+P |
| Delete item | ⌘⌫ | Ctrl+Backspace or Ctrl+Delete |
| Help | ⌘/ | Ctrl+/ |
| Close | Esc | Esc |

Type to search. Pinned items stay at the top, don't count toward the limit and are never removed
automatically. The tray menu also has the 10 most recent items, Pause Recording, Clear History
(keeps pinned items), Settings, Help and Quit. Help is a short version of this guide.

The history list opens on the screen the mouse pointer is on.

### Typing an item instead of pasting

Some places don't accept paste, such as a remote desktop (RDP) session or a login screen. Select an item and press
⌘T / Ctrl+T: ClipStack closes the list and types the item into the app in front, one key at a time. Items of up
to 255 characters can be typed. The clipboard isn't changed.

- Each character is sent as the key that makes it on a **US keyboard layout**. If the computer you're typing
  into uses another layout, some symbols will come out differently.
- Turn Caps Lock off first, or letters will come out in the wrong case.
- A line break is typed as Enter and a tab as Tab.
- Characters that aren't on a US keyboard (accented letters, emoji) are sent as text. That works in local apps
  but may not get through to a remote session.
- Typing needs the same Accessibility permission as the shortcut (macOS).

### Settings

- **Number of copies to keep**: 1 to 1000 (default 50). Lowering it removes the oldest copies right away.
- **Keep history after quitting**: off keeps history in memory only and deletes the saved file.
- **Don't record passwords**: skips copies that password managers mark as private
  (`org.nspasteboard.ConcealedType` on macOS, the clipboard-history opt-out formats on Windows).
- **Shortcut** on or off, and its letter.
- **Paste the chosen item into the app in front**: after you choose an item, ClipStack sends ⌘V / Ctrl+V.
- **Start ClipStack when I log in**: a LaunchAgent on macOS, the `Run` registry key on Windows.

Files are stored in `~/Library/Application Support/ClipStack` (macOS) or `%APPDATA%\ClipStack` (Windows).
History is saved as plain JSON, readable by anything running as you.

### macOS permission

The global shortcut and automatic paste need **System Settings › Privacy & Security › Accessibility**.
macOS asks the first time; if it was dismissed, Settings shows a button that opens the right pane.
Without the permission, recording and the menu bar menu still work.

## Building

Needs the .NET 10 SDK. Built with Avalonia 11 (UI) and SharpHook (global shortcut and paste).

```sh
dotnet run --project src/ClipStack          # run from source
./publish-mac.sh            # dist/ClipStack.app and dist/ClipStack-<version>-<arch>.dmg (arm64 or x64 as an argument)
./publish-windows.sh        # dist/windows-x64/ClipStack.exe, built from macOS
.\publish-windows.ps1       # the same, on Windows
```

Builds are self-contained: the target machine doesn't need .NET installed. They're unsigned
(ad-hoc signed on macOS), so the first launch shows a Gatekeeper / SmartScreen warning. On macOS, open the
`.dmg`, drag ClipStack to Applications and open it; when macOS blocks it, go to System Settings › Privacy &
Security and click **Open Anyway**. On Windows, click More info › Run anyway.

Debug builds accept `--show-history`, `--show-settings` and `--snapshot DIR` (renders open windows to PNG and quits).

`tools/make_icons.py` redraws every icon (standard library only).

## Limits

- Text only. Images and files are not recorded.
- Copies over 1,000,000 characters are skipped.
- Windows has been built but not yet tested on a Windows machine.

## Versions

`{major}.{months}.{days}` since the project started on 2026-12-15, worked out when the app is built. What changed
in each version is in [CHANGELOG.md](CHANGELOG.md), and Settings shows the version you're running.

## License

MIT. See [LICENSE](LICENSE).
