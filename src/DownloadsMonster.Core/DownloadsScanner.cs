namespace DownloadsMonster.Core;

/// <summary>Everything Nomi found in one look at the Downloads folder.</summary>
public sealed record ScanResult(
    string Folder,
    IReadOnlyList<Verdict> WouldEat,
    IReadOnlyList<Verdict> NotSure,
    IReadOnlyList<Verdict> NoRule,
    int Folders,
    IReadOnlyList<string> Log)
{
    /// <summary>Files that have a rule (the ones Nomi keeps an eye on).</summary>
    public int Watching => WouldEat.Count + NotSure.Count;

    /// <summary>Files whose time is already up.</summary>
    public int ReadyToEat => WouldEat.Count(v => v.Countdown == "ready to eat");
}

/// <summary>
/// Looks at the files directly inside the Downloads folder. Read-only: it never moves,
/// renames or deletes anything.
/// </summary>
public static class DownloadsScanner
{
    public static ScanResult Scan(string folder, DateTime nowUtc)
    {
        var log = new List<string>();
        var wouldEat = new List<Verdict>();
        var notSure = new List<Verdict>();
        var noRule = new List<Verdict>();
        var folders = 0;

        if (!Directory.Exists(folder))
        {
            log.Add($"I couldn't find the Downloads folder at {folder}.");
            return new ScanResult(folder, wouldEat, notSure, noRule, 0, log);
        }

        var dir = new DirectoryInfo(folder);
        foreach (var entry in dir.EnumerateFileSystemInfos())
        {
            try
            {
                if (entry.Attributes.HasFlag(FileAttributes.Hidden) || entry.Attributes.HasFlag(FileAttributes.System))
                    continue; // e.g. desktop.ini; not the user's files

                if (entry is DirectoryInfo)
                {
                    folders++;
                    continue; // folders are never touched in this version
                }

                var file = (FileInfo)entry;
                var arrived = file.CreationTimeUtc > file.LastWriteTimeUtc ? file.CreationTimeUtc : file.LastWriteTimeUtc;
                var verdict = Nomi.Judge(new FileFacts(file.Name, file.FullName, file.Length, arrived), nowUtc);

                switch (verdict.Status)
                {
                    case VerdictStatus.WouldEat: wouldEat.Add(verdict); break;
                    case VerdictStatus.NotSure: notSure.Add(verdict); break;
                    default: noRule.Add(verdict); break;
                }
                log.Add($"{file.Name}: {verdict.Reason}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Add($"{entry.Name}: I couldn't read this file, so I left it alone. ({ex.Message})");
            }
        }

        wouldEat.Sort((a, b) => Nullable.Compare(a.EatsAtUtc, b.EatsAtUtc));
        notSure.Sort((a, b) => string.Compare(a.File.Name, b.File.Name, StringComparison.OrdinalIgnoreCase));
        noRule.Sort((a, b) => string.Compare(a.File.Name, b.File.Name, StringComparison.OrdinalIgnoreCase));
        log.Add($"Looked at {wouldEat.Count + notSure.Count + noRule.Count} files and {folders} folders. Nothing was moved or deleted.");

        return new ScanResult(folder, wouldEat, notSure, noRule, folders, log);
    }
}
