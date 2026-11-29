# Downloads Monster: UI

The app has three surfaces: the **main window**, the **stomach and log** screen, and the **ask-first notification**.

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
| Countdown tag | background #2A2348, text #C9BCFF |
| "Not sure" (orange) | background #241B10, border #5A4020, text #FFC285 |
| Pinned / eating on (green) | background #14261C, border #285238, text #8FE0B0 |
| File icon tile (grey) | background #262236, icon #ADA7C2 |

**Shapes:** window corners 20px, cards 12–16px, buttons 10px, status pills (like "Preview mode") fully rounded. Countdown tags are **not** ovals: small tags with 6px corners and a clock icon. Buttons are at least 36–40px tall.

## Nomi, the monster

- The "Drippy" shape: a purple dome (#7C5CE6) with a melty, dripping bottom edge, two small darker horns (#5B3FC4), a lighter belly spot (#9B82F0), **one big white eye** with a dark pupil, and a smile with one small tooth.
- The source art is `assets/nomi.svg`; the app icon (`src/DownloadsMonster.App/Assets/nomi.ico`) is made from it.
- **Full-belly version** (after eating): a rounder body, a bigger belly, and a closed, happy curved eye.
- A small version of Nomi is the app's logo in the title bar and the notification.
- Nomi talks to the user through speech bubbles, in a friendly first-person voice ("Hi, I'm Nomi…").

## Main window (preview mode)

**Title bar:** small Nomi logo, "Downloads Monster", an orange pill saying "Preview mode · nothing is being deleted", and on the right an **Eating** on/off switch.

**Left panel:**
- A large Nomi.
- A speech bubble, e.g. "Hi, I'm Nomi. Preview week, day 3. I would eat 6 things. Look over my list. Nothing goes until you switch eating on."
- Counts: Watching, Would eat, Needs you, Pinned (never eaten), Other files (no rule).
- Links: "Open stomach and log", "Edit rules".

**Right side, three sections:**

1. **"I would eat these"** ("Each one says why. Pin anything you want to keep.")
   One row per file: grey file icon, file name · type, the reason in muted text (e.g. "Warframe is installed (found in your apps). No shortcut opens this file."), a countdown tag with a clock icon ("eats in 5 days"), and a pin button.
2. **"Not sure, you decide"** ("When a check fails, I never guess. I ask.")
   Orange card per file with the reason (e.g. "Not in your installed apps. It might be a portable app you open from here.") and two buttons: **Keep it** (purple) and **Let it eat**.
3. **"Pinned, never eaten"**
   Green chips, one per pinned file, each with a pin icon.

Files that got a "Not now" show **"waiting for your OK"** instead of a countdown.

## Stomach and log screen (eating on)

**Title bar:** logo, "Downloads Monster", a green pill saying "Eating is on · everything can be rescued", and a "Back to my list" link.

**Left panel:** full-belly Nomi, with a speech bubble like "Nomi here. I ate 3 things today. They stay in my stomach for 7 days, then go to the Recycle Bin. Changed your mind? Hit Rescue."

**Right side:**

1. **"In my stomach"** ("Rescue puts the file back in Downloads, exactly where it was.")
   One row per eaten file: name, why it was eaten, days left ("7 days left"), and a **Rescue** button.
2. **"Log"** ("Every check and every action, written down.")
   A monospace list of timestamped lines, e.g.:
   - `09:00  Warframe.Setup.exe: installed app found, no shortcut points here. Eaten.`
   - `09:00  ToolSetup.exe: not found in installed apps. Skipped, asked you.`
   - `09:01  Moved 3 files to the stomach. Nothing permanently deleted.`

## Ask-first notification

- Header: small Nomi logo, "Nomi · Downloads Monster · now".
- Title: "Can I eat 3 files?"
- The file names, one per line.
- A note: "They'd stay in my stomach for 7 days, so you can still rescue them."
- Three buttons: **Not now**, **Show me**, **Yes, eat** (purple, primary).
- It is shown as a standard Windows notification, so Windows draws the frame and the app controls the text, icon and buttons.
