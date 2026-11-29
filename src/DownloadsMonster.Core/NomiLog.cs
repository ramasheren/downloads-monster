namespace DownloadsMonster.Core;

/// <summary>Nomi's diary: every check and every action, in plain sentences, kept in a text file.</summary>
public sealed class NomiLog
{
    private const int Keep = 300;
    private readonly string? _path;
    private readonly List<string> _recent = new();
    private readonly object _gate = new();

    public NomiLog(string? path = null)
    {
        _path = path;
        if (path is null) return;
        try
        {
            if (File.Exists(path))
                _recent.AddRange(File.ReadLines(path).TakeLast(Keep));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Newest last.</summary>
    public IReadOnlyList<string> Recent
    {
        get { lock (_gate) return _recent.ToList(); }
    }

    public void Add(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm}  {message}";
        lock (_gate)
        {
            _recent.Add(line);
            if (_recent.Count > Keep) _recent.RemoveRange(0, _recent.Count - Keep);
            if (_path is null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllLines(_path, new[] { line });
                TrimFile();
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private void TrimFile()
    {
        // Keep the file from growing forever: once it's big, keep the last 5000 lines.
        var info = new FileInfo(_path!);
        if (info.Length < 2_000_000) return;
        var lines = File.ReadLines(_path!).TakeLast(5000).ToList();
        File.WriteAllLines(_path!, lines);
    }
}
