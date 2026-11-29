using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using DownloadsMonster.Core;
using Microsoft.Win32;

namespace DownloadsMonster.App;

/// <summary>
/// The installer checks from docs/decisions.md:
/// 1. Is it installed? (Windows' installed-programs list; for .msi, the exact product ID.)
/// 2. Does a desktop, Start menu or taskbar shortcut open it?
/// </summary>
internal sealed class WindowsChecks : ISystemChecks
{
    private const string UninstallPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
    private List<string>? _appNames;
    private HashSet<string>? _shortcutTargets;

    public void Refresh()
    {
        _appNames = ReadInstalledApps();
        _shortcutTargets = ReadShortcutTargets();
    }

    public InstallCheck CheckInstalled(FileFacts file)
    {
        if (Path.GetExtension(file.Name).Equals(".msi", StringComparison.OrdinalIgnoreCase))
            return CheckMsi(file.FullPath);

        if (_appNames is null) return new InstallCheck(null, null);
        var match = AppMatcher.Match(file.Name, file.ProductName, _appNames);
        return match is null ? new InstallCheck(false, null) : new InstallCheck(true, match);
    }

    public bool? ShortcutPointsTo(string fullPath)
    {
        if (_shortcutTargets is null) return null;
        return _shortcutTargets.Contains(Path.GetFullPath(fullPath));
    }

    // ---------- Installed apps ("Apps & features") ----------

    private static List<string>? ReadInstalledApps()
    {
        try
        {
            var names = new List<string>();
            foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var uninstall = root.OpenSubKey(UninstallPath);
                if (uninstall is null) continue;
                foreach (var sub in uninstall.GetSubKeyNames())
                {
                    using var app = uninstall.OpenSubKey(sub);
                    if (app?.GetValue("DisplayName") is string name && !string.IsNullOrWhiteSpace(name))
                        names.Add(name.Trim());
                }
            }
            return names.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch
        {
            return null; // couldn't check, so installers become "not sure"
        }
    }

    // ---------- Shortcuts ----------

    private static IEnumerable<string> ShortcutFolders()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
    }

    private static HashSet<string>? ReadShortcutTargets()
    {
        object? shell;
        try { shell = ShellLinks.CreateShell(); }
        catch { return null; }
        if (shell is null) return null;

        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        try
        {
            foreach (var folder in ShortcutFolders())
            {
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) continue;
                foreach (var lnk in Directory.EnumerateFiles(folder, "*.lnk", options))
                {
                    try
                    {
                        var target = ShellLinks.Target(shell, lnk);
                        if (target is not null) targets.Add(Path.GetFullPath(target));
                    }
                    catch
                    {
                        // one broken shortcut shouldn't stop the rest
                    }
                }
            }
            return targets;
        }
        catch
        {
            return null;
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }

    // ---------- .msi product ID ----------

    private static InstallCheck CheckMsi(string path)
    {
        try
        {
            if (MsiOpenDatabase(path, IntPtr.Zero, out var db) != 0) return new InstallCheck(null, null);
            string? code, name;
            try
            {
                code = ReadProperty(db, "ProductCode");
                name = ReadProperty(db, "ProductName");
            }
            finally
            {
                MsiCloseHandle(db);
            }

            if (code is null) return new InstallCheck(null, null);
            return MsiQueryProductState(code) == InstallStateDefault
                ? new InstallCheck(true, name ?? Path.GetFileNameWithoutExtension(path))
                : new InstallCheck(false, null);
        }
        catch
        {
            return new InstallCheck(null, null);
        }
    }

    private static string? ReadProperty(IntPtr db, string property)
    {
        if (MsiDatabaseOpenView(db, $"SELECT `Value` FROM `Property` WHERE `Property`='{property}'", out var view) != 0)
            return null;
        try
        {
            if (MsiViewExecute(view, IntPtr.Zero) != 0) return null;
            if (MsiViewFetch(view, out var record) != 0) return null;
            try
            {
                var size = 1024u;
                var buffer = new StringBuilder((int)size);
                return MsiRecordGetString(record, 1, buffer, ref size) == 0 ? buffer.ToString() : null;
            }
            finally
            {
                MsiCloseHandle(record);
            }
        }
        finally
        {
            MsiCloseHandle(view);
        }
    }

    private const int InstallStateDefault = 5; // INSTALLSTATE_DEFAULT: installed

    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiOpenDatabase(string szDatabasePath, IntPtr szPersist, out IntPtr phDatabase);

    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiDatabaseOpenView(IntPtr hDatabase, string szQuery, out IntPtr phView);

    [DllImport("msi.dll")]
    private static extern uint MsiViewExecute(IntPtr hView, IntPtr hRecord);

    [DllImport("msi.dll")]
    private static extern uint MsiViewFetch(IntPtr hView, out IntPtr phRecord);

    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiRecordGetString(IntPtr hRecord, uint iField, StringBuilder szValueBuf, ref uint pcchValueBuf);

    [DllImport("msi.dll")]
    private static extern uint MsiCloseHandle(IntPtr hAny);

    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern int MsiQueryProductState(string szProduct);
}
