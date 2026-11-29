namespace DownloadsMonster.Core;

/// <summary>Sends a file to the Windows Recycle Bin. Returns true only if the file is really gone from its folder.</summary>
public interface IRecycleBin
{
    bool Recycle(string fullPath);
}

/// <summary>
/// Nomi's stomach: a hidden folder inside Downloads where eaten files wait 7 days.
/// Files are only ever moved here, back to Downloads (Rescue), or to the Recycle Bin.
/// Nothing is deleted permanently.
/// </summary>
public sealed class Stomach
{
    public const int Days = 7;
    public const string FolderName = ".nomi-stomach";

    private readonly string _downloads;
    private readonly AppState _state;
    private readonly NomiLog _log;

    public Stomach(string downloads, AppState state, NomiLog log)
    {
        _downloads = Path.GetFullPath(downloads);
        _state = state;
        _log = log;
        Folder = Path.Combine(_downloads, FolderName);
    }

    public string Folder { get; }

    public IReadOnlyList<StomachItem> Items => _state.Stomach.OrderByDescending(i => i.EatenUtc).ToList();

    public static int DaysLeft(StomachItem item, DateTime nowUtc) =>
        Math.Max(0, (int)Math.Ceiling(Days - (nowUtc - item.EatenUtc).TotalDays));

    /// <summary>Moves one file from Downloads into the stomach. Returns false (and logs why) if it can't.</summary>
    public bool Eat(Verdict verdict, DateTime nowUtc)
    {
        var source = Path.GetFullPath(verdict.File.FullPath);
        var name = verdict.File.Name;

        if (!string.Equals(Path.GetDirectoryName(source), _downloads, StringComparison.OrdinalIgnoreCase))
        {
            _log.Add($"{name}: not directly in Downloads, so I won't touch it.");
            return false;
        }
        if (_state.IsPinned(source))
        {
            _log.Add($"{name}: pinned, so I didn't eat it.");
            return false;
        }
        if (!File.Exists(source))
        {
            _log.Add($"{name}: it's gone already, nothing to eat.");
            return false;
        }

        var id = Guid.NewGuid().ToString("N")[..12];
        var dir = Path.Combine(Folder, id);
        var dest = Path.Combine(dir, name);
        try
        {
            EnsureFolder();
            Directory.CreateDirectory(dir);
            File.Move(source, dest);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Add($"{name}: I couldn't eat it, maybe it's open somewhere. I'll try again later. ({ex.Message})");
            TryRemoveEmptyFolder(dir);
            return false;
        }

        _state.Stomach.Add(new StomachItem
        {
            Id = id,
            FileName = name,
            OriginalPath = source,
            StoredPath = dest,
            EatenUtc = nowUtc,
            Reason = verdict.Reason,
            SizeBytes = verdict.File.SizeBytes,
        });
        _log.Add($"{name}: {verdict.Reason} Eaten. It stays in my stomach for {Days} days.");
        return true;
    }

    /// <summary>Puts a file back in Downloads where it was. Returns the path it went to, or null.</summary>
    public string? Rescue(string id)
    {
        var item = _state.Stomach.FirstOrDefault(i => i.Id == id);
        if (item is null) return null;

        if (!File.Exists(item.StoredPath))
        {
            _log.Add($"{item.FileName}: I couldn't find it in my stomach anymore, so I can't rescue it.");
            _state.Stomach.Remove(item);
            return null;
        }

        var target = FreeName(item.OriginalPath);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(item.StoredPath, target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Add($"{item.FileName}: I couldn't put it back. ({ex.Message})");
            return null;
        }

        _state.Stomach.Remove(item);
        TryRemoveEmptyFolder(Path.GetDirectoryName(item.StoredPath)!);
        var note = string.Equals(target, item.OriginalPath, StringComparison.OrdinalIgnoreCase)
            ? "back in Downloads"
            : $"back in Downloads as {Path.GetFileName(target)} (a file with the old name was already there)";
        _log.Add($"{item.FileName}: rescued, {note}.");
        return target;
    }

    public int RescueAll() => _state.Stomach.ToList().Count(i => Rescue(i.Id) is not null);

    /// <summary>Sends files that have been in the stomach for 7 days to the Recycle Bin.</summary>
    public int SendOldToRecycleBin(DateTime nowUtc, IRecycleBin bin)
    {
        var sent = 0;
        foreach (var item in _state.Stomach.Where(i => nowUtc - i.EatenUtc >= TimeSpan.FromDays(Days)).ToList())
        {
            if (!File.Exists(item.StoredPath))
            {
                _log.Add($"{item.FileName}: already gone from my stomach.");
                _state.Stomach.Remove(item);
                continue;
            }

            if (bin.Recycle(item.StoredPath))
            {
                _state.Stomach.Remove(item);
                TryRemoveEmptyFolder(Path.GetDirectoryName(item.StoredPath)!);
                _log.Add($"{item.FileName}: {Days} days in my stomach are up. Sent to the Recycle Bin, so you can still get it back from there.");
                sent++;
            }
            else
            {
                _log.Add($"{item.FileName}: I couldn't send it to the Recycle Bin, so it stays in my stomach for now.");
            }
        }
        return sent;
    }

    private void EnsureFolder()
    {
        var info = Directory.CreateDirectory(Folder);
        try
        {
            if (!info.Attributes.HasFlag(FileAttributes.Hidden))
                info.Attributes |= FileAttributes.Hidden;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException) { }
    }

    /// <summary>Only removes Nomi's own per-file folder, and only when it's empty.</summary>
    private void TryRemoveEmptyFolder(string dir)
    {
        try
        {
            if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static string FreeName(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!;
        var stem = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (var n = 1; ; n++)
        {
            var candidate = Path.Combine(dir, n == 1 ? $"{stem} (rescued){ext}" : $"{stem} (rescued {n}){ext}");
            if (!File.Exists(candidate)) return candidate;
        }
    }
}
