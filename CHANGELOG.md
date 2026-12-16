# Changelog

Versions follow [Semantic Versioning](https://semver.org/).

## v1.4.0 — 2026-12-16
### Added
- English UI, now the default. Traditional Chinese (繁體中文) can be chosen in **Settings → Language** and applies right away.
- Dates follow the UI language (for example `12/15 (Tue)` or `12/15 (週二)`).

### Changed
- New logo: a solid-color frame around a black "M" drawn as a heartbeat line, replacing the yellow and blue note.
- README, CHANGELOG, `.gitignore` and `build.bat` messages are now in English.
- On a fresh install, the default lists and welcome notes follow the UI language. Existing list names and notes are kept as they are.

## v1.3.0 — 2026-12-16
### Added
- **iOS (light) theme**: system gray background, rounded white columns, borderless cards with soft shadows, icon-style list headers and blue toolbar text.
- **Winamp (classic dark) theme**: metallic toolbar, beveled columns, black LCD-style list headers and status bar with green text and yellow counts.

### Changed
- **The Y2K theme is now silver** and renamed "Y2K (millennium silver)": silver chrome gradient background, glossy silver pill headers (the list color appears as a small dot) and a silver and ice-blue palette, with no pink or purple.
- Theme order: Default, iOS, Dark, Winamp, Y2K.

## v1.2.0 — 2026-12-16
### Added
- A Windows taskbar icon: click it to bring the board back. It also shows in On desktop mode.
- A new multi-size icon (16–256 px), used for the exe, the taskbar and the system tray.
- A **Show icon on the taskbar** setting, on by default.

### Changed
- The window has a normal title bar with minimize and maximize buttons.
- With the taskbar icon on, the close button (✕) minimizes to the taskbar instead of hiding in the system tray. Turn the option off to get the old behavior.
- In On desktop mode, the board rises to the front when you open it from the taskbar or click it, and sinks back when you switch to another app.

## v1.1.0 — 2026-12-11
### Added
- Themes: Default (soft light), Dark (midnight) and Y2K, chosen in **Settings → Theme**.
  - Dark: dark cards with a color strip, dark title bar and scroll bars (Windows 10 1809 or later).
  - Y2K: gradient background, glossy cards and list headers, chrome toolbar.
- The app version appears in the bottom-left corner of the **Settings** window.
- The board color can be reset to the theme default with one click.

### Changed
- The default look changed from a dark slate background to the soft light theme. If you had not customized the board color, it switches to the new theme automatically.

## v1.0.0 — 2026-12-11
- First release (DeskBoard renamed to Mello): lists, drag and drop, colors, priority, due dates and reminders, On desktop mode, backup to a cloud folder and sync between computers.
