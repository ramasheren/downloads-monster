# Downloads Monster

A Windows app that keeps your Downloads folder tidy. A little purple monster named **Nomi** eats files you don't need anymore, but only after asking, and everything it eats can be rescued.

## Get it

1. Open the [**Releases**](../../releases) page and pick the newest **Nomi build** (or go straight to [the latest one](../../releases/latest)).
2. Download **DownloadsMonster.exe** and double-click it. Nomi sets itself up, starts with Windows and lives in the tray.
3. Windows may say "Windows protected your PC" because the app isn't signed yet. Click **More info → Run anyway**.

## What it does

- Eats files whose time is up: installers after 1 week (only if they're installed and no shortcut opens them), zip, rar and 7z files after 1 week, documents, images and .dll files after 2 weeks. Videos and other files are never eaten.
- Shows a small notification when it eats something.
- Eaten files wait 7 days in Nomi's stomach, where **Rescue** puts them back. Then they go to the Recycle Bin.
- Pin anything to keep it forever. Files Nomi isn't sure about wait for you to decide.
- To update, download the newest exe and open it. To remove Nomi, uninstall **Downloads Monster** from Windows' Installed apps. Everything in the stomach goes back to Downloads first.

The full plan is in [docs/decisions.md](docs/decisions.md) and the look in [docs/ui.md](docs/ui.md).
