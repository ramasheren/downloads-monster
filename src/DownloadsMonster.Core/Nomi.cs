namespace DownloadsMonster.Core;

/// <summary>What Nomi knows about one file, read from disk.</summary>
/// <param name="ArrivedUtc">When the file landed in Downloads (the later of its created and modified times).</param>
/// <param name="ProductName">The product name inside an .exe or .msi, if it has one.</param>
public sealed record FileFacts(string Name, string FullPath, long SizeBytes, DateTime ArrivedUtc, string? ProductName = null);

/// <summary>Result of "is this installer's app installed?". Installed is null when the check couldn't run.</summary>
public sealed record InstallCheck(bool? Installed, string? AppName);

/// <summary>Checks that need Windows (installed apps, shortcuts). Swapped for fakes in tests.</summary>
public interface ISystemChecks
{
    /// <summary>Re-read installed apps and shortcuts. Called once per look at Downloads.</summary>
    void Refresh();

    InstallCheck CheckInstalled(FileFacts file);

    /// <summary>True if a desktop, Start menu or taskbar shortcut opens this file. Null if shortcuts couldn't be read.</summary>
    bool? ShortcutPointsTo(string fullPath);
}

/// <summary>Used when no system checks are available: nothing can be confirmed.</summary>
public sealed class NoSystemChecks : ISystemChecks
{
    public void Refresh() { }
    public InstallCheck CheckInstalled(FileFacts file) => new(null, null);
    public bool? ShortcutPointsTo(string fullPath) => null;
}

public enum VerdictStatus
{
    /// <summary>Has a rule and passed every check. Shows a countdown, then gets eaten.</summary>
    WouldEat,
    /// <summary>A check couldn't be confirmed. Never eaten without the user's OK.</summary>
    NotSure,
    /// <summary>No rule for this file type. Never eaten.</summary>
    NoRule,
    /// <summary>The user pinned it. Never eaten.</summary>
    Pinned,
    /// <summary>A shortcut opens it, so it's an app the user runs. Never eaten.</summary>
    Protected,
}

/// <summary>Nomi's opinion on one file, with the reason in plain words.</summary>
public sealed record Verdict(
    FileFacts File,
    FileKind Kind,
    VerdictStatus Status,
    DateTime? EatsAtUtc,
    string Reason,
    string? Countdown)
{
    public bool IsDue(DateTime nowUtc) => Status == VerdictStatus.WouldEat && EatsAtUtc is { } t && t <= nowUtc;
}

/// <summary>Decides what Nomi would do with each file. Pure logic: it never touches the disk.</summary>
public static class Nomi
{
    public const string DueText = "eating soon";

    public static Verdict Judge(FileFacts file, DateTime nowUtc, ISystemChecks? checks = null, bool pinned = false)
    {
        checks ??= new NoSystemChecks();
        var kind = Rules.KindOf(file.Name);
        var wait = Rules.WaitFor(kind);
        var arrived = Arrived(file.ArrivedUtc, nowUtc);

        if (pinned)
            return new Verdict(file, kind, VerdictStatus.Pinned, null, "You pinned this, so I never eat it.", null);

        if (wait is null)
        {
            var ext = Path.GetExtension(file.Name);
            var what = string.IsNullOrEmpty(ext) ? "files without an extension" : $"{ext.ToLowerInvariant()} files";
            return new Verdict(file, kind, VerdictStatus.NoRule, null,
                $"There's no rule for {what} yet, so I never eat these.", null);
        }

        var shortcut = checks.ShortcutPointsTo(file.FullPath);
        if (shortcut == true)
            return new Verdict(file, kind, VerdictStatus.Protected, null,
                "A shortcut opens this file, so it's something you use. I never eat it.", null);

        var eatsAt = file.ArrivedUtc + wait.Value;
        var waitText = wait.Value.TotalDays == 7 ? "1 week" : $"{wait.Value.TotalDays / 7:0} weeks";

        if (kind == FileKind.Installer)
        {
            if (shortcut is null)
                return new Verdict(file, kind, VerdictStatus.NotSure, eatsAt,
                    "I couldn't read your shortcuts, so I can't tell if this is an app you open from here. I won't guess.", null);

            var install = checks.CheckInstalled(file);
            if (install.Installed is null)
                return new Verdict(file, kind, VerdictStatus.NotSure, eatsAt,
                    "I couldn't check whether this is installed, so I won't guess.", null);

            if (install.Installed == false)
                return new Verdict(file, kind, VerdictStatus.NotSure, eatsAt,
                    "Not in your installed apps. It might be a portable app you open from here.", null);

            return new Verdict(file, kind, VerdictStatus.WouldEat, eatsAt,
                $"{install.AppName} is installed (found in your apps). No shortcut opens this file. Installers get eaten after {waitText}.",
                Countdown(eatsAt, nowUtc));
        }

        return new Verdict(file, kind, VerdictStatus.WouldEat, eatsAt,
            $"{Rules.Describe(kind)} that arrived {arrived}. {Plural(kind)} get eaten after {waitText}.",
            Countdown(eatsAt, nowUtc));
    }

    public static string Countdown(DateTime eatsAtUtc, DateTime nowUtc)
    {
        var daysLeft = (int)Math.Ceiling((eatsAtUtc - nowUtc).TotalDays);
        return daysLeft switch
        {
            <= 0 => DueText,
            1 => "eats in 1 day",
            _ => $"eats in {daysLeft} days",
        };
    }

    private static string Arrived(DateTime arrivedUtc, DateTime nowUtc)
    {
        var days = (int)Math.Floor((nowUtc - arrivedUtc).TotalDays);
        return days switch
        {
            <= 0 => "today",
            1 => "yesterday",
            _ => $"{days} days ago",
        };
    }

    private static string Plural(FileKind kind) => kind switch
    {
        FileKind.Document => "Documents",
        FileKind.Image => "Images",
        FileKind.ProgramExtension => "Stray program extensions",
        FileKind.Archive => "Zip, rar and 7z files",
        _ => "Files like this",
    };
}
