using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using DownloadsMonster.Core;
using Forms = System.Windows.Forms;

namespace DownloadsMonster.App;

/// <summary>
/// Starts Nomi. The app lives in the tray (by the clock) and checks Downloads every hour,
/// even when the window is closed. It starts with Windows.
///
/// Launch options:
///   (none)        open the window
///   --background  start quietly in the tray (used when Windows starts)
///   --uninstall   put the stomach back in Downloads and remove Nomi
/// </summary>
public partial class App : Application
{
    private const string MutexName = @"Local\DownloadsMonster.Nomi";
    private const string ShowEventName = @"Local\DownloadsMonster.Show";
    private const string QuitEventName = @"Local\DownloadsMonster.Quit";
    private static readonly TimeSpan CheckEvery = TimeSpan.FromHours(1);

    private Mutex? _mutex;
    private Forms.NotifyIcon? _tray;
    private DispatcherTimer? _timer;
    private MainWindow? _window;
    private bool _checking;
    private bool _toldAboutTray;

    public NomiEngine Engine { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var background = e.Args.Contains("--background", StringComparer.OrdinalIgnoreCase);

        if (e.Args.Contains("--uninstall", StringComparer.OrdinalIgnoreCase))
        {
            Uninstall();
            Shutdown();
            return;
        }

        // Opened from Downloads (or anywhere else)? Install or update, then hand over to the installed copy.
        if (!Setup.IsRunningInstalled)
        {
            InstallAndLaunch();
            Shutdown();
            return;
        }

        _mutex = new Mutex(true, MutexName, out var firstInstance);
        if (!firstInstance)
        {
            if (!background) Signal(ShowEventName); // Nomi is already running: just show its window
            Shutdown();
            return;
        }

        var downloads = KnownFolders.Downloads();
        var log = new NomiLog(Path.Combine(Setup.DataDir, "nomi.log"));
        Engine = new NomiEngine(downloads, Path.Combine(Setup.DataDir, "state.json"), log, new WindowsChecks(), new RecycleBin());

        CreateTray();
        ListenForOtherInstances();

        // First check shortly after start, then every hour.
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(background ? 60 : 5) };
        _timer.Tick += async (_, _) =>
        {
            _timer.Interval = CheckEvery;
            await CheckNowAsync();
        };
        _timer.Start();

        if (!background) ShowWindow();
    }

    // ---------- Checks ----------

    /// <summary>Runs a check now. Returns what happened, or null if a check was already running or failed.</summary>
    public async Task<CheckResult?> CheckNowAsync()
    {
        if (_checking) return null;
        _checking = true;
        try
        {
            var result = await Task.Run(() => Engine.RunCheck(DateTime.UtcNow));
            if (result.Eaten.Count > 0) NotifyAte(result.Eaten);
            _window?.Render(result.Scan);
            return result;
        }
        catch (Exception ex)
        {
            Engine.Log.Add($"Something went wrong during my check, so I didn't eat anything. ({ex.Message})");
            return null;
        }
        finally
        {
            _checking = false;
        }
    }

    private void NotifyAte(IReadOnlyList<string> eaten)
    {
        var title = eaten.Count == 1 ? "I ate 1 file" : $"I ate {eaten.Count} files";
        var names = string.Join(", ", eaten.Take(3)) + (eaten.Count > 3 ? $" and {eaten.Count - 3} more" : "");
        var stays = eaten.Count == 1 ? "It stays" : "They stay";
        _tray?.ShowBalloonTip(8000, title, $"{names}. {stays} in my stomach for {Stomach.Days} days. Click to rescue.", Forms.ToolTipIcon.None);
    }

    // ---------- Window and tray ----------

    public void ShowWindow()
    {
        if (_window is null)
        {
            _window = new MainWindow(this);
            _window.Closed += (_, _) =>
            {
                _window = null;
                if (_toldAboutTray) return;
                _toldAboutTray = true;
                _tray?.ShowBalloonTip(5000, "I'm still here",
                    "I keep watching your Downloads from the tray. Right-click my icon to open me or quit.", Forms.ToolTipIcon.None);
            };
            _window.Show();
        }
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void CreateTray()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open Downloads Monster", null, (_, _) => ShowWindow());
        menu.Items.Add("Check now", null, async (_, _) => await CheckNowAsync());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit (stop watching until next start)", null, (_, _) => Quit());

        _tray = new Forms.NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "Downloads Monster",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowWindow();
        _tray.BalloonTipClicked += (_, _) => ShowWindow();
    }

    private static System.Drawing.Icon LoadTrayIcon()
    {
        var resource = GetResourceStream(new Uri("pack://application:,,,/Assets/nomi.ico"));
        return resource is null ? System.Drawing.SystemIcons.Application : new System.Drawing.Icon(resource.Stream);
    }

    public void Quit()
    {
        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        try { _mutex?.ReleaseMutex(); } catch { }
        base.OnExit(e);
    }

    // ---------- One Nomi at a time ----------

    private void ListenForOtherInstances()
    {
        var show = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        var quit = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName);
        var thread = new Thread(() =>
        {
            while (true)
            {
                var which = WaitHandle.WaitAny(new WaitHandle[] { show, quit });
                if (which == 0) Dispatcher.InvokeAsync(ShowWindow);
                else { Dispatcher.InvokeAsync(Quit); return; }
            }
        })
        { IsBackground = true, Name = "Nomi listener" };
        thread.Start();
    }

    private static void Signal(string name)
    {
        if (EventWaitHandle.TryOpenExisting(name, out var handle))
            using (handle) handle.Set();
    }

    /// <summary>Asks a running Nomi to quit and waits until it has.</summary>
    private static void StopRunningInstance()
    {
        if (!Mutex.TryOpenExisting(MutexName, out var mutex)) return;
        using (mutex)
        {
            Signal(QuitEventName);
            try
            {
                if (mutex.WaitOne(TimeSpan.FromSeconds(10))) mutex.ReleaseMutex();
            }
            catch (AbandonedMutexException)
            {
                // the other Nomi exited: that's what we wanted
                try { mutex.ReleaseMutex(); } catch { }
            }
        }
    }

    // ---------- Install, update, uninstall ----------

    private void InstallAndLaunch()
    {
        try
        {
            StopRunningInstance();
            Setup.Install(Environment.ProcessPath!);
            Process.Start(new ProcessStartInfo(Setup.InstalledExe) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"I couldn't set myself up: {ex.Message}", "Downloads Monster",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Uninstall()
    {
        var answer = MessageBox.Show(
            "Uninstall Downloads Monster?\n\nEverything in my stomach goes back to your Downloads folder first.",
            "Downloads Monster", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        StopRunningInstance();
        var rescued = 0;
        try
        {
            var log = new NomiLog(Path.Combine(Setup.DataDir, "nomi.log"));
            var engine = new NomiEngine(KnownFolders.Downloads(), Path.Combine(Setup.DataDir, "state.json"),
                log, new NoSystemChecks(), new RecycleBin());
            rescued = engine.RescueAll();
            log.Add($"Uninstalled. Put {rescued} files from my stomach back in Downloads.");
            var stomach = engine.Stomach.Folder;
            if (Directory.Exists(stomach) && !Directory.EnumerateFileSystemEntries(stomach).Any())
                Directory.Delete(stomach); // Nomi's own empty folder
        }
        catch (Exception ex)
        {
            MessageBox.Show($"I couldn't empty my stomach: {ex.Message}\nI'm not uninstalling so nothing gets lost.",
                "Downloads Monster", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Setup.RemoveTraces();
        MessageBox.Show($"Bye! I put {rescued} file{(rescued == 1 ? "" : "s")} from my stomach back in your Downloads.",
            "Downloads Monster", MessageBoxButton.OK, MessageBoxImage.Information);
        if (Setup.IsRunningInstalled) Setup.ScheduleProgramFolderRemoval();
    }
}
