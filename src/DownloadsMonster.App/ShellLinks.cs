using System.IO;
using System.Runtime.InteropServices;

namespace DownloadsMonster.App;

/// <summary>Reads and creates Windows shortcuts (.lnk) through the built-in WScript.Shell COM object.</summary>
internal static class ShellLinks
{
    public static object? CreateShell()
    {
        var type = Type.GetTypeFromProgID("WScript.Shell");
        return type is null ? null : Activator.CreateInstance(type);
    }

    public static string? Target(object shell, string lnkPath)
    {
        dynamic s = shell;
        object shortcut = s.CreateShortcut(lnkPath);
        try
        {
            dynamic sc = shortcut;
            string? target = sc.TargetPath;
            return string.IsNullOrWhiteSpace(target) ? null : target;
        }
        finally
        {
            Marshal.FinalReleaseComObject(shortcut);
        }
    }

    public static void Create(string lnkPath, string target, string arguments, string description)
    {
        var shell = CreateShell() ?? throw new InvalidOperationException("WScript.Shell is not available.");
        try
        {
            dynamic s = shell;
            object shortcut = s.CreateShortcut(lnkPath);
            try
            {
                dynamic sc = shortcut;
                sc.TargetPath = target;
                sc.Arguments = arguments;
                sc.WorkingDirectory = Path.GetDirectoryName(target);
                sc.IconLocation = target + ",0";
                sc.Description = description;
                sc.Save();
            }
            finally
            {
                Marshal.FinalReleaseComObject(shortcut);
            }
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }
}
