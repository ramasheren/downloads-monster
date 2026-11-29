using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace DownloadsMonster.App;

/// <summary>
/// Installs Nomi for the current user (no admin needed): copies the app to
/// %LOCALAPPDATA%\Programs\Downloads Monster, adds a Start menu shortcut, starts it with
/// Windows, and lists it in "Installed apps" so it can be uninstalled normally.
/// </summary>
internal static class Setup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "DownloadsMonster";
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DownloadsMonster";

    private static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public static string InstallDir => Path.Combine(LocalAppData, "Programs", "Downloads Monster");
    public static string InstalledExe => Path.Combine(InstallDir, "DownloadsMonster.exe");
    public static string DataDir => Path.Combine(LocalAppData, "DownloadsMonster");

    private static string StartMenuLink =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Downloads Monster.lnk");

    public static bool IsRunningInstalled =>
        string.Equals(Path.GetFullPath(Environment.ProcessPath ?? ""), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase);

    public static void Install(string sourceExe)
    {
        Directory.CreateDirectory(InstallDir);

        // The old copy may take a moment to let go of the file after it quits.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Copy(sourceExe, InstalledExe, overwrite: true);
                break;
            }
            catch (IOException) when (attempt < 20)
            {
                Thread.Sleep(500);
            }
        }

        using (var run = Registry.CurrentUser.CreateSubKey(RunKey))
            run.SetValue(RunName, $"\"{InstalledExe}\" --background");

        using (var u = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            u.SetValue("DisplayName", "Downloads Monster");
            u.SetValue("DisplayIcon", InstalledExe);
            u.SetValue("DisplayVersion", typeof(Setup).Assembly.GetName().Version?.ToString(3) ?? "0.2.0");
            u.SetValue("Publisher", "Rama Sheren");
            u.SetValue("InstallLocation", InstallDir);
            u.SetValue("UninstallString", $"\"{InstalledExe}\" --uninstall");
            u.SetValue("NoModify", 1, RegistryValueKind.DWord);
            u.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }

        try
        {
            ShellLinks.Create(StartMenuLink, InstalledExe, "", "Downloads Monster keeps your Downloads folder tidy");
        }
        catch
        {
            // The app still works without a Start menu shortcut.
        }
    }

    /// <summary>Removes the startup entry, the Start menu shortcut and the "Installed apps" entry.</summary>
    public static void RemoveTraces()
    {
        try
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            run?.DeleteValue(RunName, throwOnMissingValue: false);
        }
        catch { }

        try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, throwOnMissingSubKey: false); }
        catch { }

        try
        {
            if (File.Exists(StartMenuLink)) File.Delete(StartMenuLink); // Nomi's own shortcut, not a user file
        }
        catch { }
    }

    /// <summary>Removes Nomi's program folder a few seconds after this process exits.</summary>
    public static void ScheduleProgramFolderRemoval()
    {
        Process.Start(new ProcessStartInfo("cmd.exe", $"/c timeout /t 3 /nobreak > nul & rmdir /s /q \"{InstallDir}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WindowStyle = ProcessWindowStyle.Hidden,
        });
    }
}
