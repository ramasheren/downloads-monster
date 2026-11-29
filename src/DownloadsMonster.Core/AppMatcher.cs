using System.Text;

namespace DownloadsMonster.Core;

/// <summary>
/// Matches an installer to an app in Windows' installed-programs list by name.
/// Uses the product name inside the file first, then the file name with words like
/// "setup", "x64" and version numbers taken out.
/// </summary>
public static class AppMatcher
{
    private static readonly HashSet<string> Noise = new(StringComparer.OrdinalIgnoreCase)
    {
        "setup", "install", "installer", "installation", "web", "online", "offline", "full",
        "x64", "x86", "amd64", "arm64", "x", "amd", "arm", "aarch", "win", "win32", "win64", "windows", "64bit", "32bit", "bit",
        "latest", "release", "stable", "beta", "user", "system", "portable", "msi", "exe", "the", "for",
        "lite", "update", "free", "download",
    };

    // Product names that say nothing about which app it is.
    private static readonly HashSet<string> GenericProducts = new(StringComparer.OrdinalIgnoreCase)
    {
        "", "setup", "installer", "nsis", "inno setup", "install", "microsoft windows operating system",
        "self-extracting archive", "winrar", "7-zip",
    };

    /// <summary>The installed app this file belongs to, or null if none matches.</summary>
    public static string? Match(string fileName, string? productName, IEnumerable<string> installedNames)
    {
        var installed = installedNames
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => (Name: n, Tokens: Tokens(n)))
            .Where(x => x.Tokens.Count > 0)
            .ToList();

        var candidates = new List<List<string>>();
        if (productName is not null && !GenericProducts.Contains(productName.Trim()))
            candidates.Add(Tokens(productName));
        candidates.Add(Tokens(Path.GetFileNameWithoutExtension(fileName)));

        foreach (var cand in candidates)
        {
            if (cand.Sum(t => t.Length) < 4) continue; // too short to trust
            foreach (var app in installed)
            {
                if (cand.All(t => app.Tokens.Contains(t)) ||
                    string.Concat(cand) == string.Concat(app.Tokens))
                    return app.Name;
            }
        }
        return null;
    }

    /// <summary>Lowercase words, split on symbols and camelCase, without noise words or version numbers.</summary>
    public static List<string> Tokens(string text)
    {
        var words = new List<string>();
        var current = new StringBuilder();

        void Flush()
        {
            if (current.Length > 0) { words.Add(current.ToString()); current.Clear(); }
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (!char.IsLetterOrDigit(c)) { Flush(); continue; }

            if (current.Length > 0)
            {
                var prev = text[i - 1];
                var lowerToUpper = char.IsLower(prev) && char.IsUpper(c);
                var acronymEnd = char.IsUpper(prev) && char.IsUpper(c) && i + 1 < text.Length && char.IsLower(text[i + 1]);
                var letterDigit = char.IsLetter(prev) != char.IsLetter(c);
                if (lowerToUpper || acronymEnd || letterDigit) Flush();
            }
            current.Append(char.ToLowerInvariant(c));
        }
        Flush();

        // Drop noise words, plain numbers (versions) and a lone "v" (from "v1.2").
        return words
            .Where(w => !Noise.Contains(w))
            .Where(w => !w.All(char.IsDigit))
            .Where(w => w != "v")
            .ToList();
    }
}
