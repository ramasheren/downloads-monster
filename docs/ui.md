# Downloads Monster: UI

The app has three surfaces: the **main window**, the **tray icon**, and the **"I ate" notification**. (Today the stomach and log are sections of the main window; a separate screen may come with the full UI step.)

## Style

**Font:** Nunito (weights 400, 600, 700, 800).

**Colors (dark mode, calm):**

| Role | Hex |
|---|---|
| Outer background | #0B0A12 |
| Window background | #15121E |
| Side panel / log box | #1B1826 |
| Cards, secondary buttons | #221E30 |
| Borders | #2A2540 / #3A3452 |
| Main text | #ECE8F7 |
| Muted text | #ADA7C2 |
| Accent (primary buttons, links) | #A08BFF, with dark text #14111D on it |
| Countdown text | #C9BCFF (text only, no box) |
| "Not sure" mark (amber) | #D9A66A, only for the small "?" and the "Should I eat these?" count |
| Pinned / eating on mark (green) | #6FBF8E, only for small marks: the dot by "Eating on" and pin icons |
| File icon tile (grey) | background #262236, icon #ADA7C2 |

**Shapes:** window corners 20px, cards 12–16px, buttons 10px. Buttons are at least 32–40px tall.

**Keep it calm (the owner's rules):**
- **No ovals or pills anywhere.** Status is a small line of text, not a shape.
- **No big colored areas.** Every card is the same grey card. Green and amber are only small marks (a dot, a "?", a pin icon), never backgrounds or long text.
- **No preview mode, ever.**

## Nomi, the monster

- The "Drippy" shape: a purple dome (#7C5CE6) with a melty, dripping bottom edge, two small darker horns (#5B3FC4), a lighter belly spot (#9B82F0), **one big white eye** with a dark pupil, and a smile with one small tooth.
- The source art is `assets/nomi.svg`; the app icon (`src/DownloadsMonster.App/Assets/nomi.ico`) is made from it.
- **Full-belly version** (after eating): a rounder body, a bigger belly, and a closed, happy curved eye.
- A small version of Nomi is the app's logo in the title bar and the notification.
- Nomi talks to the user through speech bubbles, in a friendly first-person voice ("Hi, I'm Nomi…").

## Main window

**Title bar:** Nomi logo, "Downloads Monster", and a quiet grey status line with a tiny green square in front: "Eating on · rescue anything for 7 days".

**Left panel (fixed, it never scrolls; only the right side scrolls):**
- Nomi.
- A speech bubble, e.g. "Hi, I'm Nomi. Eating is on. I'll eat 6 things when their time is up. I'm not sure about 1 file. Should I eat it? 3 in my stomach. Changed your mind? Hit Rescue."
- One row per section, with the same names and a count: **Will be eaten**, **Should I eat these?** (amber number), **In my stomach**, **Will never be eaten**. **Click a row to jump** to that section on the right (it scrolls so the section title is at the top; the row lights up grey on hover).
- One button: **Open Downloads folder**. (No "Check now": checks are automatic every hour. The lists refresh whenever you open or come back to the window.)

**Right side: four sections, in this order, then the log.** Every file is in exactly one section.

1. **"Will be eaten"** ("I'll eat these when their time is up. Each one says why. Pin anything you want to keep.")
   One row per file: grey file icon, file name · type, the reason in muted text (e.g. "Google Chrome is installed (found in your apps). No shortcut opens this file."), the countdown as plain soft-purple text ("eats in 5 days", or "eating soon"), and a **Pin** button.
2. **"Should I eat these?"** (only shown when there's something) ("I couldn't confirm these are safe to eat, so I'm asking. I won't eat them unless you say so.")
   A normal grey card per file, with a small amber "?" where the file icon goes, the reason (e.g. "Not in your installed apps. It might be a portable app you open from here."), and two buttons: **Keep it** (purple, pins it) and **Let it eat**.
3. **"In my stomach"** ("Gone from your Downloads. Rescue puts a file back exactly where it was, and pins it. After 7 days, files go to the Recycle Bin.")
   One row per eaten file: name, why it was eaten, days left ("7 days left"), and a **Rescue** button.
4. **"Will never be eaten"** ("I'll never eat these. Each one says why.")
   Everything Nomi will never touch, in one list: files you pinned (small green pin, with **Unpin**), apps a shortcut opens (small green pin), and file types with no rule (grey file icon, "There's no rule for .mp4 files yet…"). A line under it says how many folders there are ("Plus 2 folders. I never touch folders.").

Then **"Log"**: newest first, monospace, timestamped lines.

## Log lines

Examples:
- `2026-11-29 09:00  Warframe.Setup.exe: Warframe is installed (found in your apps). No shortcut opens this file. Installers get eaten after 1 week. Eaten. It stays in my stomach for 7 days.`
- `2026-11-29 09:00  Checked Downloads: ate 1, 13 will be eaten later, 1 I'm not sure about, 0 sent to the Recycle Bin.`
- `2026-12-06 09:00  notes.pdf: 7 days in my stomach are up. Sent to the Recycle Bin, so you can still get it back from there.`

## Names

- The **app** is called **Downloads Monster** everywhere Windows shows a name: Start menu, tray, notifications, Installed apps, Releases.
- **Nomi** is only the monster: the character in the window who talks in the speech bubble.

## Tray icon

- Nomi's face in the tray; its name there is "Downloads Monster". Double-click opens the window.
- Right-click menu: **Open Downloads Monster**, **Quit (stop watching until next start)**.
- The first time the window is closed, Nomi says once: "I'm still here. I keep watching your Downloads from the tray."

## "I ate" notification

- A standard Windows notification from "Downloads Monster", with the whole Nomi as its icon, shown right after Nomi eats.
- Title: "I ate 3 files".
- Text: the file names (up to 3, then "and N more"), then "They stay in my stomach for 7 days. Click to rescue." ("It stays" for one file.)
- Clicking it opens the window.
