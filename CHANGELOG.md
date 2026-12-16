# Changelog

Versions follow [Semantic Versioning](https://semver.org/).

## v1.5.0 — 2026-12-16
### Added
- **WIP limits**: give any list a maximum number of open cards (Settings → Limit list, or right-click a list header → Set WIP limit…). The header shows `2/3`, plus `full` when the list is full. A full list refuses new cards: dragging onto it shows a "no entry" cursor and a red tint, and dropping, creating, editing, duplicating or un-doing a card into it shows a warning ("Multitasking is bad for your health"). Done cards do not count toward the limit.
- **Checklists**: break a card into sub-items in the edit dialog (add with Enter, check, reorder, rename with a double-click, remove). Cards show a `2/5` counter and a progress bar.
- **Done list** (Settings): cards moved into it get every checklist item checked automatically. Detected automatically on upgrade (a list named "Done" or "已完成").
- **In-progress list** (Settings): cards moved into it are assigned to you and stamped with today's date, shown on the card as an avatar, your name and "Started 12/16". The name defaults to your Windows user name and can be changed in Settings. Right-click → Unassign removes it. Detected automatically on upgrade (a list named "Ongoing", "Doing", "In progress" or "進行中").
- **Weekly archive**: every Friday after 15:00, cards in the done list are archived automatically. If Mello was not running then, it archives the next time it starts. You can turn this off in Settings. Nothing is archived at the moment you upgrade; the first run is this Friday.
- **Archive window** (toolbar → Archive): see archived cards, restore them (WIP limits apply) or delete them permanently. Cards and whole lists can also be archived by hand from their right-click menus.

### Changed
- Data format version 4 (new fields for checklists, assignee, start date, archive and list rules). Older files are upgraded automatically.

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
