namespace DownloadsMonster.Core;

/// <summary>What Nomi knows about one file, read from disk.</summary>
/// <param name="ArrivedUtc">When the file landed in Downloads (the later of its created and modified times).</param>
public sealed record FileFacts(string Name, string FullPath, long SizeBytes, DateTime ArrivedUtc);

public enum VerdictStatus
{
    /// <summary>Has a rule and passed every check. Shows a countdown.</summary>
    WouldEat,
    /// <summary>A check couldn't be confirmed. The user decides.</summary>
    NotSure,
    /// <summary>No rule for this file type. Never eaten.</summary>
    NoRule,
}

/// <summary>Nomi's opinion on one file, with the reason in plain words.</summary>
public sealed record Verdict(
    FileFacts File,
    FileKind Kind,
    VerdictStatus Status,
    DateTime? EatsAtUtc,
    string Reason,
    string? Countdown);

/// <summary>Decides what Nomi would do with each file. Pure logic: it never touches the disk.</summary>
public static class Nomi
{
    public static Verdict Judge(FileFacts file, DateTime nowUtc)
    {
        var kind = Rules.KindOf(file.Name);
        var wait = Rules.WaitFor(kind);
        var arrived = Arrived(file.ArrivedUtc, nowUtc);

        if (wait is null)
        {
            var ext = Path.GetExtension(file.Name);
            var what = string.IsNullOrEmpty(ext) ? "files without an extension" : $"{ext.ToLowerInvariant()} files";
            return new Verdict(file, kind, VerdictStatus.NoRule, null,
                $"There's no rule for {what} yet, so I never eat these.", null);
        }

        var eatsAt = file.ArrivedUtc + wait.Value;
        var waitText = wait.Value.TotalDays == 7 ? "1 week" : $"{wait.Value.TotalDays / 7:0} weeks";

        if (kind == FileKind.Installer)
        {
            // Step 1 can't run the installed-apps and shortcut checks yet.
            // Rule: not sure? don't eat. So every installer waits for the user.
            return new Verdict(file, kind, VerdictStatus.NotSure, eatsAt,
                $"Installer that arrived {arrived}. I can't check yet whether it's installed or whether a shortcut opens it, so I won't guess.",
                null);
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
            <= 0 => "ready to eat",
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
        _ => "Files like this",
    };
}
