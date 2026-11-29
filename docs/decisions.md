# Downloads Monster: the idea and what we decided

## The idea

Downloads Monster is a Windows desktop app that keeps the Downloads folder tidy. It does this through a little monster named **Nomi**, which "eats" files that are no longer needed.

Nomi eats on its own when a file's time is up, and always says why. Every eaten file can be rescued for 7 days, and nothing is ever deleted permanently by the app.

## What gets eaten, and when

| Files | Eaten after |
|---|---|
| Installers (.exe, .msi) | 1 week |
| Documents and lecture material: Word, PDF, PowerPoint, Jupyter notebooks (.ipynb), text files (.txt, .log) and similar | 2 weeks |
| Images (PNG and similar) | 2 weeks |
| Stray program extensions (.dll) | 2 weeks |
| Archives (.zip, .rar, .7z), usually downloaded games and tools | 1 week |
| Pinned files | Never |
| Any other file type (videos, etc.) | Never, until it is given a rule |
| Folders | Never touched |

The clock starts when the file arrived in Downloads.

## How Nomi checks installers and apps

Before an installer or app counts as safe to eat, Nomi checks all of the following:

1. **Is it installed?** It looks in Windows' list of installed programs ("Apps & features") and matches the file's product name (or its file name, without words like "setup", "x64" and version numbers). For .msi files it matches the exact product ID inside the file.
2. **Does anything point to it?** It scans the shortcuts on the desktop, Start menu and taskbar. If any shortcut opens a file inside Downloads, that file is an app you use and is never eaten.
3. **Not sure? Don't eat.** If a check can't be confirmed, the file goes to "Should I eat these?". It is never eaten automatically. The user picks **Keep it** (pins it) or **Let it eat** (eats it now).

## Pinning

Every file Nomi would eat has a pin button. Pinned files are never eaten. Rescued files are pinned automatically, so they don't get eaten again.

## A file's life

1. **In Downloads.** The file stays where it is and works as normal. In the app it shows a countdown ("eats in 5 days") and the reason it will be eaten.
2. **Time is up: Nomi eats it.** No question asked (the user chose this over ask-first). Nomi then shows a quiet notification: "I ate 3 files: … They stay in my stomach for 7 days. Click to rescue."
3. **In the stomach for 7 days.** The stomach is a hidden folder inside Downloads (`.nomi-stomach`). One click on **Rescue** puts a file back in Downloads where it was, and pins it. If a file with that name is already there, the rescued one is named "name (rescued)".
4. **Recycle Bin.** After 7 days in the stomach the file goes to the Windows Recycle Bin, so it can still be recovered from there. If Windows can't recycle it, it stays in the stomach.

## Running in the background

- Nomi installs itself for the current user the first time it's opened (no admin needed): it copies itself to `%LOCALAPPDATA%\Programs\Downloads Monster`, adds a Start menu shortcut, starts with Windows, and appears in Windows' "Installed apps", where it can be uninstalled.
- Opening a newer `DownloadsMonster.exe` updates the installed copy.
- It lives in the tray (by the clock) and checks Downloads **every hour**, even when the window is closed. Right-click the tray icon to open it or quit. There is no "check now" button, because checking is automatic.
- Uninstalling puts everything in the stomach back in Downloads first.

## Safety rules

- **Only the Downloads folder** is ever touched, and only files directly inside it.
- **Nothing is deleted permanently** by the app: stomach first, then the Recycle Bin.
- **Not sure? Don't eat.** Files that fail a check are only eaten after the user says so.
- **Everything is logged.** Every check and every action is written in plain sentences in a log the user can read (in the app, and in `%LOCALAPPDATA%\DownloadsMonster\nomi.log`).

## Look and feel

- Dark mode.
- Calm colors: one purple accent and grey cards. No ovals and no big colored areas; amber and green are only small marks (see `ui.md`).
- Full UI details are in [`ui.md`](ui.md).
