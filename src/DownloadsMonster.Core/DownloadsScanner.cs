using System.Diagnostics;

namespace DownloadsMonster.Core;

/// <summary>Everything Nomi found in one look at the Downloads folder.</summary>
public sealed record ScanResult(
    string Folder,
    IReadOnlyList<Verdict> WouldEat,
    IReadOnlyList<Verdict> NotSure,
    IReadOnlyList<Verdict> NoRule,
    IReadOnlyList<Verdict> Safe,
    int Folders,
    IReadOnlyList<string> Problems)
{
    public static ScanResult Empty(string folder, string problem) =>
        new(folder, [], [], [], [], 0, [problem]);

    /// <summary>Files that have a rule (the ones Nomi keeps an eye on).</summary>
    public int Watching => WouldEat.Count + NotSure.Count;

    public IEnumerable<Verdict> Due(DateTime nowUtc) => WouldEat.Where(v => v.IsDue(nowUtc));
}

/// <summary>
/// Looks at the files directly inside the Downloads folder. Read-only: it never moves,
/// renames or deletes anything.
/// </summary>
public static class DownloadsScanner
{
    public static ScanResult Scan(string folder, DateTime nowUtc, ISystemChecks? checks = null, AppState? state = null)
    {
        checks ??= new NoSystemChecks();
        state ??= new AppState();
        var problems = new List<string>();
        var wouldEat = new List<Verdict>();
        var notSure = new List<Verdict>();
        var noRule = new List<Verdict>();
        var safe = new List<Verdict>();
        var folders = 0;

        if (!Directory.Exists(folder))
            return ScanResult.Empty(folder, $"I couldn't find the Downloads folder at {folder}.");

        try { checks.Refresh(); }
        catch (Exception ex) { problems.Add($"I couldn't read installed apps or shortcuts. ({ex.Message})"); }

        foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos())
        {
            try
            {
                if (entry.Name.Equals(Stomach.FolderName, StringComparison.OrdinalIgnoreCase))
                    continue; // my own stomach
                if (entry.Attributes.HasFlag(FileAttributes.Hidden) || entry.Attributes.HasFlag(FileAttributes.System))
                    continue; // e.g. desktop.ini; not the user's files

                if (entry is DirectoryInfo)
                {
                    folders++;
                    continue; // folders are never touched
                }

                var file = (FileInfo)entry;
                var arrived = file.CreationTimeUtc > file.LastWriteTimeUtc ? file.CreationTimeUtc : file.LastWriteTimeUtc;
                var facts = new FileFacts(file.Name, file.FullName, file.Length, arrived, ProductNameOf(file));
                var verdict = Nomi.Judge(facts, nowUtc, checks, state.IsPinned(file.FullName));

                switch (verdict.Status)
                {
                    case VerdictStatus.WouldEat: wouldEat.Add(verdict); break;
                    case VerdictStatus.NotSure: notSure.Add(verdict); break;
                    case VerdictStatus.NoRule: noRule.Add(verdict); break;
                    default: safe.Add(verdict); break;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{entry.Name}: I couldn't read this file, so I left it alone. ({ex.Message})");
            }
        }

        wouldEat.Sort((a, b) => Nullable.Compare(a.EatsAtUtc, b.EatsAtUtc));
        static int ByName(Verdict a, Verdict b) => string.Compare(a.File.Name, b.File.Name, StringComparison.OrdinalIgnoreCase);
        notSure.Sort(ByName);
        noRule.Sort(ByName);
        safe.Sort(ByName);

        return new ScanResult(folder, wouldEat, notSure, noRule, safe, folders, problems);
    }

    private static string? ProductNameOf(FileInfo file)
    {
        if (!file.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase)) return null;
        try
        {
            var name = FileVersionInfo.GetVersionInfo(file.FullName).ProductName;
            return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        }
        catch
        {
            return null;
        }
    }
}
