# Downloads Monster: the idea and what we decided

## The idea

Downloads Monster is a Windows desktop app that keeps the Downloads folder tidy. It does this through a little monster named **Nomi**, which "eats" files that are no longer needed.

Nomi never deletes anything without asking. Every file it wants to eat comes with a reason, eaten files can be rescued, and nothing is ever deleted permanently by the app.

## What gets eaten, and when

| Files | Eaten after |
|---|---|
| Installers (.exe, .msi) | 1 week |
| Documents and lecture material: Word, PDF, PowerPoint, Jupyter notebooks (.ipynb), text files (.txt, .log) and similar | 2 weeks |
| Images (PNG and similar) | 2 weeks |
| Stray program extensions (.dll) | 2 weeks |
| Pinned files | Never |
| Any other file type (zips, videos, etc.) | Never, until it is given a rule |

## How Nomi checks installers and apps

Before an installer or app counts as safe to eat, Nomi checks all of the following:

1. **Is it installed?** It looks in Windows' list of installed programs ("Apps & features") and matches the file's product name. For .msi files it matches the exact product ID inside the file.
2. **Does anything point to it?** It scans the shortcuts on the desktop, Start menu and taskbar. If any shortcut opens a file inside Downloads, that file is a portable app and is never eaten.
3. **Not sure? Don't eat.** If a check can't be confirmed, the file goes to "Not sure, you decide". The user picks **Keep it** or **Let it eat**.

## Pinning

Every file in the app has a pin button. Pinned files are never eaten.

## A file's life

1. **In Downloads.** The file stays where it is and works as normal. In the app it shows a countdown ("eats in 5 days") and the reason it will be eaten.
2. **Time is up: Nomi asks first.** A notification lists the files by name and offers three buttons:
   - **Yes, eat:** the files move to the stomach.
   - **Show me:** opens the app so the user can check the list and pin files.
   - **Not now:** see below.
3. **In the stomach for 7 days.** One click on **Rescue** puts a file back in Downloads where it was.
4. **Recycle Bin.** After 7 days in the stomach the file goes to the Windows Recycle Bin, so it can still be recovered from there.

### When the user taps "Not now"

- The files stay in Downloads, untouched. In the app they show "waiting for your OK".
- Nomi asks again **tomorrow at the same time**.
- Ignoring the notification counts as Not now. Nothing is eaten without a Yes.
- After **3 Not nows in a row** on the same file, Nomi asks once: "You keep saying no to this file. Should I pin it?" Yes pins it. No means it keeps asking daily.

## Safety rules

- **Preview week first.** For the first week Nomi deletes nothing. It only shows what it *would* eat, so the user can check its judgement before turning eating on.
- **Only the Downloads folder** is ever touched.
- **Nothing is deleted permanently** by the app: stomach first, then the Recycle Bin.
- **Everything is logged.** Every check and every action is written in plain sentences in a log the user can read.

## Look and feel

- Dark mode.
- Calm colors: one purple accent and grey file icons. Orange is used only for "not sure" and green only for pinned files or "eating is on".
- Full UI details are in [`ui.md`](ui.md).
