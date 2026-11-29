# Downloads Monster

A Windows desktop app that keeps the Downloads folder tidy. A little purple monster named **Nomi** "eats" files that are no longer needed, automatically when their time is up, and everything can be rescued for 7 days.

- What the app does and every rule: [docs/decisions.md](docs/decisions.md)
- How it looks: [docs/ui.md](docs/ui.md)

Read both before changing behaviour or UI. If a change contradicts them, update the docs in the same change.

## Hard rules (never break these)

1. **Never delete a file permanently.** Eaten files go to the stomach, then to the Windows Recycle Bin. No `File.Delete` on user files, ever.
2. **Only touch the Downloads folder.** Nothing outside it is moved, renamed or changed.
3. **Not sure? Don't eat.** If any check can't be confirmed, the file goes to "Not sure, you decide".
4. **Only files that passed every check are eaten automatically.** "Not sure" files need the user's Let it eat.
5. **Log every check and action** in plain sentences.

## Tech

- C# on .NET 10, WPF for the window.
- `src/DownloadsMonster.Core` holds the rules and scanning logic. It has no Windows-only code, so it builds and tests anywhere.
- `src/DownloadsMonster.App` is the WPF app (Windows only): installer checks (`WindowsChecks.cs`), Recycle Bin (`RecycleBin.cs`), install/uninstall (`Setup.cs`), tray and hourly timer (`App.xaml.cs`). WinForms is enabled only for the tray icon.
- Nomi's art: `assets/nomi.svg`; the icon is `src/DownloadsMonster.App/Assets/nomi.ico`.
- `tests/DownloadsMonster.Core.Tests` is a small console test runner with no NuGet packages: `dotnet run --project tests/DownloadsMonster.Core.Tests`. It exits non-zero if a test fails.
- GitHub Actions (`.github/workflows/build.yml`) runs the tests and builds `DownloadsMonster.exe` on Windows. Every push to `main` publishes it on the Releases page.

## Build plan

The owner doesn't code; they download the exe from Releases and test it. Build in small steps, safest first:

1. ✅ List what Nomi would eat and why.
2. ✅ Installer checks: installed apps (incl. .msi product ID) and shortcuts.
3. ✅ Eating for real: pinning, the stomach, Rescue, Recycle Bin after 7 days, the log, tray icon, hourly checks, "I ate" notification, start with Windows, self-install and uninstall. (The user chose no preview mode and no ask-first.)
4. Full UI polish (Nunito font, separate stomach screen, nicer layout).

## Conventions

- Commits and pull requests carry no Claude attribution: no `Co-Authored-By` or `Claude-Session` lines, no "Generated with Claude Code" footer, and commits are authored as Rama Sheren.
- User-facing text is in Nomi's friendly first-person voice and in plain words.
- Keep it calm (see `docs/ui.md`): purple accent, grey cards, **no ovals or pills, no big green or orange/yellow areas** (only tiny marks), and **no preview mode**. The owner finds these ugly.
