using System.Diagnostics;
using System.Windows;
using DownloadsMonster.Core;

namespace DownloadsMonster.App;

/// <summary>One row in a list, ready for the window to show.</summary>
public sealed class FileRow
{
    public FileRow(Verdict v)
    {
        var ext = System.IO.Path.GetExtension(v.File.Name).TrimStart('.').ToUpperInvariant();
        Badge = string.IsNullOrEmpty(ext) ? "FILE" : (ext.Length > 4 ? ext[..4] : ext);
        Title = $"{v.File.Name}  ·  {Rules.Describe(v.Kind)}";
        Reason = v.Reason;
        Countdown = v.Countdown ?? "";
    }

    public string Badge { get; }
    public string Title { get; }
    public string Reason { get; }
    public string Countdown { get; }
}

public partial class MainWindow : Window
{
    private readonly string _downloads = KnownFolders.Downloads();

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await ScanAsync();

    private async void OnRefresh(object sender, RoutedEventArgs e) => await ScanAsync();

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_downloads}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"I couldn't open the folder: {ex.Message}", "Downloads Monster");
        }
    }

    private async Task ScanAsync()
    {
        Bubble.Text = "Hi, I'm Nomi. Let me look at your Downloads…";
        FolderText.Text = $"Looking at: {_downloads}";

        // Read-only scan, off the UI thread so the window stays responsive.
        ScanResult result;
        try
        {
            result = await Task.Run(() => DownloadsScanner.Scan(_downloads, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            Bubble.Text = $"Oops, I couldn't look at your Downloads folder. Nothing was touched. ({ex.Message})";
            return;
        }

        WouldEatList.ItemsSource = result.WouldEat.Select(v => new FileRow(v)).ToList();
        NotSureList.ItemsSource = result.NotSure.Select(v => new FileRow(v)).ToList();
        WouldEatEmpty.Visibility = result.WouldEat.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        NotSureEmpty.Visibility = result.NotSure.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        NoRuleText.Text = result.NoRule.Count == 0 && result.Folders == 0
            ? "None."
            : string.Join(", ", result.NoRule.Select(v => v.File.Name))
              + (result.Folders > 0 ? $"{(result.NoRule.Count > 0 ? ", plus " : "")}{result.Folders} folder{(result.Folders == 1 ? "" : "s")} (I don't touch folders)" : "");

        CountWatching.Text = result.Watching.ToString();
        CountWouldEat.Text = result.WouldEat.Count.ToString();
        CountNotSure.Text = result.NotSure.Count.ToString();
        CountNoRule.Text = result.NoRule.Count.ToString();

        LogText.Text = string.Join(Environment.NewLine, result.Log);
        Bubble.Text = BubbleText(result);
    }

    private static string BubbleText(ScanResult r)
    {
        var things = r.WouldEat.Count == 1 ? "1 thing" : $"{r.WouldEat.Count} things";
        var text = "Hi, I'm Nomi. This is preview mode, so I'm only looking. ";
        text += r.WouldEat.Count == 0
            ? "Right now I wouldn't eat anything."
            : $"I would eat {things}" + (r.ReadyToEat > 0 ? $", and {r.ReadyToEat} {(r.ReadyToEat == 1 ? "is" : "are")} ready now." : " when their time is up.");
        if (r.NotSure.Count > 0)
            text += $" {r.NotSure.Count} {(r.NotSure.Count == 1 ? "file needs" : "files need")} you to decide.";
        text += " Look over my list. Nothing goes anywhere yet.";
        return text;
    }
}
