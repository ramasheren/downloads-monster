using System.Diagnostics;
using System.Windows;
using DownloadsMonster.Core;

namespace DownloadsMonster.App;

/// <summary>One file row, ready for the window to show.</summary>
public sealed class FileRow
{
    public FileRow(Verdict v)
    {
        Verdict = v;
        var ext = System.IO.Path.GetExtension(v.File.Name).TrimStart('.').ToUpperInvariant();
        Badge = string.IsNullOrEmpty(ext) ? "FILE" : (ext.Length > 4 ? ext[..4] : ext);
        Title = $"{v.File.Name}  ·  {Rules.Describe(v.Kind)}";
        Reason = v.Reason;
        Countdown = v.Countdown ?? "";
        UnpinVisibility = v.Status == VerdictStatus.Pinned ? Visibility.Visible : Visibility.Collapsed;
    }

    public Verdict Verdict { get; }
    public string Badge { get; }
    public string Title { get; }
    public string Reason { get; }
    public string Countdown { get; }
    public Visibility UnpinVisibility { get; }
}

/// <summary>One file in the stomach.</summary>
public sealed class StomachRow
{
    public StomachRow(StomachItem item, DateTime nowUtc)
    {
        Id = item.Id;
        Title = item.FileName;
        Reason = item.Reason;
        var days = Stomach.DaysLeft(item, nowUtc);
        DaysLeft = days switch
        {
            0 => "going to the Recycle Bin",
            1 => "1 day left",
            _ => $"{days} days left",
        };
    }

    public string Id { get; }
    public string Title { get; }
    public string Reason { get; }
    public string DaysLeft { get; }
}

public partial class MainWindow : Window
{
    private readonly App _app;
    private NomiEngine Engine => _app.Engine;

    public MainWindow(App app)
    {
        _app = app;
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await RefreshAsync();

    public async Task RefreshAsync()
    {
        FolderText.Text = $"Watching: {Engine.Downloads}";
        try
        {
            var scan = await Task.Run(() => Engine.Look(DateTime.UtcNow));
            Render(scan);
        }
        catch (Exception ex)
        {
            Bubble.Text = $"Oops, I couldn't look at your Downloads folder. Nothing was touched. ({ex.Message})";
        }
    }

    public void Render(ScanResult scan)
    {
        var now = DateTime.UtcNow;
        var stomach = Engine.Stomach.Items;

        NotSureList.ItemsSource = scan.NotSure.Select(v => new FileRow(v)).ToList();
        NotSureSection.Visibility = scan.NotSure.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        WouldEatList.ItemsSource = scan.WouldEat.Select(v => new FileRow(v)).ToList();
        WouldEatEmpty.Visibility = scan.WouldEat.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        StomachList.ItemsSource = stomach.Select(i => new StomachRow(i, now)).ToList();
        StomachEmpty.Visibility = stomach.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        SafeList.ItemsSource = scan.Safe.Select(v => new FileRow(v)).ToList();
        SafeEmpty.Visibility = scan.Safe.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var folders = scan.Folders > 0 ? $"{scan.Folders} folder{(scan.Folders == 1 ? "" : "s")} (I don't touch folders)" : null;
        var names = scan.NoRule.Select(v => v.File.Name).ToList();
        if (folders is not null) names.Add(folders);
        NoRuleText.Text = names.Count == 0 ? "None." : string.Join(", ", names);

        CountWatching.Text = scan.Watching.ToString();
        CountNotSure.Text = scan.NotSure.Count.ToString();
        CountStomach.Text = stomach.Count.ToString();
        CountSafe.Text = scan.Safe.Count.ToString();
        CountNoRule.Text = scan.NoRule.Count.ToString();

        LogText.Text = string.Join(Environment.NewLine, Engine.Log.Recent.Reverse().Take(80));
        Bubble.Text = BubbleText(scan, stomach.Count);
    }

    private static string BubbleText(ScanResult r, int inStomach)
    {
        var parts = new List<string> { "Hi, I'm Nomi. Eating is on." };
        parts.Add(r.WouldEat.Count switch
        {
            0 => "Nothing to eat right now.",
            1 => "I'll eat 1 thing when its time is up.",
            _ => $"I'll eat {r.WouldEat.Count} things when their time is up.",
        });
        if (r.NotSure.Count > 0)
            parts.Add(r.NotSure.Count == 1 ? "1 file needs you to decide." : $"{r.NotSure.Count} files need you to decide.");
        if (inStomach > 0)
            parts.Add($"{inStomach} in my stomach. Changed your mind? Hit Rescue.");
        return string.Join(" ", parts);
    }

    // ---------- Buttons ----------

    private static FileRow? RowOf(object sender) => (sender as FrameworkElement)?.Tag as FileRow;

    private async void OnCheckNow(object sender, RoutedEventArgs e)
    {
        await _app.CheckNowAsync();
        await RefreshAsync();
    }

    private async void OnPin(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        Engine.SetPinned(row.Verdict.File.FullPath, true);
        await RefreshAsync();
    }

    private async void OnUnpin(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        Engine.SetPinned(row.Verdict.File.FullPath, false);
        await RefreshAsync();
    }

    private async void OnKeep(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        Engine.SetPinned(row.Verdict.File.FullPath, true);
        await RefreshAsync();
    }

    private async void OnLetEat(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        Engine.EatNow(row.Verdict, DateTime.UtcNow);
        await RefreshAsync();
    }

    private async void OnRescue(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not StomachRow row) return;
        if (Engine.Rescue(row.Id) is null)
            MessageBox.Show(this, "I couldn't put that one back. The log says why.", "Downloads Monster");
        await RefreshAsync();
    }

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Engine.Downloads}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"I couldn't open the folder: {ex.Message}", "Downloads Monster");
        }
    }
}
