using System.Text.Json;

namespace DownloadsMonster.Core;

/// <summary>One file waiting in Nomi's stomach.</summary>
public sealed class StomachItem
{
    public string Id { get; set; } = "";
    public string FileName { get; set; } = "";
    public string OriginalPath { get; set; } = "";
    public string StoredPath { get; set; } = "";
    public DateTime EatenUtc { get; set; }
    public string Reason { get; set; } = "";
    public long SizeBytes { get; set; }
}

/// <summary>What Nomi remembers between runs: pins and the stomach. Saved as JSON.</summary>
public sealed class AppState
{
    public List<string> Pins { get; set; } = new();
    public List<StomachItem> Stomach { get; set; } = new();

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static AppState Load(string path)
    {
        try
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<AppState>(File.ReadAllText(path)) ?? new AppState();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A broken state file must never stop Nomi; start fresh (the stomach folder still has the files).
        }
        return new AppState();
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, Json));
        File.Move(temp, path, overwrite: true);
    }

    public bool IsPinned(string fullPath) => Pins.Contains(fullPath, StringComparer.OrdinalIgnoreCase);

    public void SetPinned(string fullPath, bool pinned)
    {
        Pins.RemoveAll(p => string.Equals(p, fullPath, StringComparison.OrdinalIgnoreCase));
        if (pinned) Pins.Add(fullPath);
    }
}
