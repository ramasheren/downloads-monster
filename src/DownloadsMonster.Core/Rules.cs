namespace DownloadsMonster.Core;

/// <summary>The kinds of files Nomi has rules for (see docs/decisions.md).</summary>
public enum FileKind
{
    Installer,
    Document,
    Image,
    ProgramExtension,
    /// <summary>Zip, rar and 7z downloads (games and the like): 1 week.</summary>
    Archive,
    /// <summary>No rule yet: never eaten.</summary>
    Other,
}

/// <summary>Which extensions belong to which kind, and how long each kind waits before Nomi wants to eat it.</summary>
public static class Rules
{
    private static readonly Dictionary<string, FileKind> KindByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        // Installers: 1 week
        [".exe"] = FileKind.Installer,
        [".msi"] = FileKind.Installer,

        // Documents and lecture material: 2 weeks
        [".doc"] = FileKind.Document,
        [".docx"] = FileKind.Document,
        [".odt"] = FileKind.Document,
        [".rtf"] = FileKind.Document,
        [".pdf"] = FileKind.Document,
        [".ppt"] = FileKind.Document,
        [".pptx"] = FileKind.Document,
        [".odp"] = FileKind.Document,
        [".ipynb"] = FileKind.Document,
        [".txt"] = FileKind.Document,
        [".log"] = FileKind.Document,
        [".md"] = FileKind.Document,

        // Images: 2 weeks
        [".png"] = FileKind.Image,
        [".jpg"] = FileKind.Image,
        [".jpeg"] = FileKind.Image,
        [".gif"] = FileKind.Image,
        [".bmp"] = FileKind.Image,
        [".webp"] = FileKind.Image,
        [".heic"] = FileKind.Image,

        // Stray program extensions: 2 weeks
        [".dll"] = FileKind.ProgramExtension,

        // Archives (downloaded games, tools and so on): 1 week, like installers
        [".zip"] = FileKind.Archive,
        [".rar"] = FileKind.Archive,
        [".7z"] = FileKind.Archive,
    };

    public static FileKind KindOf(string fileName) =>
        KindByExtension.TryGetValue(Path.GetExtension(fileName), out var kind) ? kind : FileKind.Other;

    /// <summary>How long a file of this kind stays before Nomi wants to eat it. Null means never.</summary>
    public static TimeSpan? WaitFor(FileKind kind) => kind switch
    {
        FileKind.Installer => TimeSpan.FromDays(7),
        FileKind.Archive => TimeSpan.FromDays(7),
        FileKind.Document => TimeSpan.FromDays(14),
        FileKind.Image => TimeSpan.FromDays(14),
        FileKind.ProgramExtension => TimeSpan.FromDays(14),
        _ => null,
    };

    public static string Describe(FileKind kind) => kind switch
    {
        FileKind.Installer => "Installer",
        FileKind.Document => "Document",
        FileKind.Image => "Image",
        FileKind.ProgramExtension => "Program extension",
        FileKind.Archive => "Archive",
        _ => "Other",
    };
}
