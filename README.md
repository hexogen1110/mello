# Mello

Mello ("My Trello", and a nod to *mellow*) is a lightweight, local, Trello-style sticky-note board for Windows. It can sit on your desktop like a widget. There is nothing to install: the exe is under 200 KB and usually uses 20–40 MB of RAM.

The UI is in English by default. You can switch to Traditional Chinese (繁體中文) in **Settings → Language**.

## Running
- Double-click `Mello.exe`. It needs .NET Framework 4.x, which ships with Windows 10 and 11.
- To build it yourself, double-click `build.bat`. It compiles `Mello.cs` with the `csc.exe` that comes with Windows.
- The exe is not signed, so Windows SmartScreen may warn about an unknown publisher on first run. Click **More info → Run anyway**.

## Features
| Feature | How |
|---|---|
| Lists (columns) | **Lists** on the toolbar, right-click a list header, or **＋ Add list**. Rename, recolor and reorder lists. |
| New note | **＋ New note**, the ＋ on a list header, `Ctrl+N`, or the global hotkey `Ctrl+Alt+N`. |
| Edit | Double-click a note to change its title, notes, list, priority, due date, color and done state. `Ctrl+Enter` saves. |
| Move / reorder | Drag and drop to another list or to another position in the same list. |
| Quick actions | Right-click a note: done, priority, due-date shortcuts, color, move to list, duplicate, delete. |
| Priority | Low / Normal / High / Urgent, shown as a colored bar and a tag. |
| Checklists | Split a card into sub-items in the edit dialog. The card shows a `2/5` counter and a progress bar. |
| WIP limits | Limit how many open cards a list can hold (Settings → Limit list, or right-click the list header). A full list refuses new cards and warns you: multitasking is bad for your health. |
| List rules | **In-progress list**: cards moved in are assigned to you and stamped with today's date. **Done list**: cards moved in get every checklist item checked. Both are set in Settings. |
| Archive | Every Friday after 15:00, cards in the done list are archived automatically (can be turned off). **Archive** on the toolbar shows archived cards, where you can restore or delete them. |
| Due reminders | A reminder pops up before the due time (60 minutes by default) and again when it is due. Snooze it, or mark the note as done. Reminders missed while Mello was closed appear the next time it starts. |
| Filter / sort / search | Filter by all, open, due today, overdue, due in 7 days or high priority. Sort manually, by due date, by priority or by creation time. |
| Window modes | **On desktop** keeps the board below all other windows, even after Win+D. **Normal** is a regular window. **On top** keeps it above other windows. |
| Themes | Default (soft light), iOS (light), Dark (midnight), Winamp (classic dark) and Y2K (millennium silver), in **Settings → Theme**. You can also pick a custom board color. |
| Appearance | Opacity, column width and board color in **Settings**. |
| Language | English (default) or Traditional Chinese, in **Settings → Language**. Switching takes effect immediately. |
| Taskbar / tray | Mello shows an icon on the taskbar. Click it to bring the board back; the close button minimizes it to the taskbar. To keep Mello in the system tray only, turn the taskbar icon off in **Settings**. `Ctrl+Alt+B` shows or hides the board. Mello can start with Windows. |

## Data and Google Drive backup
- Your data lives in `data.json` (UTF-8 JSON) next to the exe. Move the whole folder and everything comes with it.
- **Cloud backup**: in **Settings**, point the backup folder at a folder synced by **Google Drive for desktop** (for example `G:\My Drive`). Mello writes:
  - `Mello\data.json`: the latest version
  - `Mello\history\data-YYYYMMDD.json`: a daily snapshot, kept for 30 days by default
  - Google Drive takes care of the upload.
- On first run, Mello looks for Google Drive and asks whether to back up there.
- **Several computers**: at startup, if the cloud copy is newer and was saved on another computer, Mello asks whether to load it. If both computers changed the data, the other computer's version is saved as `history\conflict-*.json` instead of being overwritten.
- **Restore**: **Backup → Load from backup…** lets you pick the latest version or any daily snapshot. Your current data is first saved as `data.before-load-*.json`.

## Upgrading from DeskBoard
Mello is the renamed DeskBoard. The first time `Mello.exe` runs, it:
- copies `DeskBoard\data.json` from the sibling folder if the `Mello` folder has no `data.json` yet;
- renames `DeskBoard\` to `Mello\` in the cloud backup folder;
- replaces the DeskBoard "start with Windows" registry entry with Mello's.

Once everything looks right, you can delete the old `DeskBoard` folder.

## Versioning
The current version appears in the bottom-left corner of the **Settings** window. Versions follow [Semantic Versioning](https://semver.org/) (`MAJOR.MINOR.PATCH`): bug fixes bump PATCH, new features bump MINOR, and only breaking changes bump MAJOR. Each version has a matching git tag (for example `v1.4.0`). See [CHANGELOG.md](CHANGELOG.md) for what changed.

## Development
- The whole app is one source file, `Mello.cs`, written in C# 5 for .NET Framework 4.x. The icon is `Mello.ico`, which is embedded into the exe at build time.
- The version is defined in `AppInfo.Version` and in the `AssemblyVersion` attributes at the top of the file.
- UI strings are written in Traditional Chinese and wrapped in `U.T(...)`. The English text comes from the table in class `U`. To add or change a string, update both the call site and that table.
- `data.json` holds personal notes and is excluded by `.gitignore`, so it never ends up in git.
