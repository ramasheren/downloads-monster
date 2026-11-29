// A tiny test runner with no NuGet packages. Run: dotnet run --project tests/DownloadsMonster.Core.Tests
using DownloadsMonster.Core;

var now = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
var failures = 0;
var passed = 0;

void Check(string name, bool ok, string? detail = null)
{
    if (ok) { passed++; return; }
    failures++;
    Console.WriteLine($"FAIL  {name}{(detail is null ? "" : $"  ({detail})")}");
}

var allClear = new FakeChecks { Installed = true, AppName = "Warframe", Shortcut = false };
Verdict JudgeAged(string name, double daysOld, ISystemChecks? checks = null, bool pinned = false) =>
    Nomi.Judge(new FileFacts(name, "/downloads/" + name, 100, now.AddDays(-daysOld)), now, checks ?? allClear, pinned);

// --- Kinds and waits ---
Check("pdf is a document", Rules.KindOf("notes.PDF") == FileKind.Document);
Check("ipynb is a document", Rules.KindOf("lecture3.ipynb") == FileKind.Document);
Check("png is an image", Rules.KindOf("shot.png") == FileKind.Image);
Check("msi is an installer", Rules.KindOf("setup.msi") == FileKind.Installer);
Check("dll is a program extension", Rules.KindOf("x.dll") == FileKind.ProgramExtension);
Check("zip is an archive", Rules.KindOf("game.ZIP") == FileKind.Archive);
Check("rar and 7z are archives", Rules.KindOf("a.rar") == FileKind.Archive && Rules.KindOf("b.7z") == FileKind.Archive);
Check("archives wait 1 week", Rules.WaitFor(FileKind.Archive) == TimeSpan.FromDays(7));
Check("mp4 has no rule", Rules.KindOf("movie.mp4") == FileKind.Other);
Check("installers wait 1 week", Rules.WaitFor(FileKind.Installer) == TimeSpan.FromDays(7));
Check("documents wait 2 weeks", Rules.WaitFor(FileKind.Document) == TimeSpan.FromDays(14));
Check("other never eaten", Rules.WaitFor(FileKind.Other) is null);

// --- Verdicts ---
var doc = JudgeAged("notes.pdf", 3);
Check("fresh doc would be eaten later", doc.Status == VerdictStatus.WouldEat);
Check("fresh doc countdown", doc.Countdown == "eats in 11 days", doc.Countdown);
Check("fresh doc not due", !doc.IsDue(now));
Check("doc reason says why", doc.Reason == "Document that arrived 3 days ago. Documents get eaten after 2 weeks.", doc.Reason);

var oldImage = JudgeAged("shot.png", 20);
Check("old image is due", oldImage.IsDue(now) && oldImage.Countdown == Nomi.DueText, oldImage.Countdown);
Check("half a day left says 1 day", JudgeAged("a.txt", 13.5).Countdown == "eats in 1 day");
Check("arrived today", JudgeAged("b.txt", 0.2).Reason.Contains("arrived today"));
Check("arrived yesterday", JudgeAged("c.txt", 1.5).Reason.Contains("arrived yesterday"));

var pinned = JudgeAged("old.pdf", 100, pinned: true);
Check("pinned is never eaten", pinned.Status == VerdictStatus.Pinned && !pinned.IsDue(now));

var installed = JudgeAged("Warframe.Setup.exe", 10);
Check("installed installer would be eaten", installed.Status == VerdictStatus.WouldEat && installed.IsDue(now));
Check("installed installer reason", installed.Reason.StartsWith("Warframe is installed (found in your apps). No shortcut opens this file."), installed.Reason);

var notInstalled = JudgeAged("Tool.exe", 10, new FakeChecks { Installed = false, Shortcut = false });
Check("unknown exe is not sure", notInstalled.Status == VerdictStatus.NotSure && !notInstalled.IsDue(now));
Check("unknown exe reason", notInstalled.Reason.StartsWith("Not in your installed apps."), notInstalled.Reason);

var cantCheck = JudgeAged("Tool.exe", 10, new FakeChecks { Installed = null, Shortcut = false });
Check("unchecked install is not sure", cantCheck.Status == VerdictStatus.NotSure);

var noShortcuts = JudgeAged("Tool.exe", 10, new FakeChecks { Installed = true, AppName = "Tool", Shortcut = null });
Check("unreadable shortcuts means not sure", noShortcuts.Status == VerdictStatus.NotSure);

var portable = JudgeAged("Portable.exe", 10, new FakeChecks { Installed = true, AppName = "X", Shortcut = true });
Check("shortcut target is protected", portable.Status == VerdictStatus.Protected && !portable.IsDue(now));

Check("no checks at all means installers are not sure", JudgeAged("a.exe", 30, new NoSystemChecks()).Status == VerdictStatus.NotSure);
Check("docs still eaten without system checks", JudgeAged("a.pdf", 30, new NoSystemChecks()).IsDue(now));

var zip = JudgeAged("game.zip", 8);
Check("old zip is eaten", zip.Status == VerdictStatus.WouldEat && zip.IsDue(now));
Check("zip reason", zip.Reason == "Archive that arrived 8 days ago. Zip, rar and 7z files get eaten after 1 week.", zip.Reason);
Check("fresh zip waits", JudgeAged("game.zip", 2).Countdown == "eats in 5 days");
var mp4 = JudgeAged("movie.mp4", 100);
Check("mp4 is never eaten", mp4.Status == VerdictStatus.NoRule && mp4.EatsAtUtc is null);
Check("mp4 reason", mp4.Reason == "There's no rule for .mp4 files yet, so I never eat these.", mp4.Reason);

// --- Matching installers to installed apps ---
var apps = new[] { "Google Chrome", "Microsoft Visual Studio Code (User)", "Warframe", "Zoom Workplace", "Python 3.12.4 (64-bit)", "Steam" };
Check("match by file name", AppMatcher.Match("Warframe.Setup.exe", null, apps) == "Warframe");
Check("match camelCase file name", AppMatcher.Match("ChromeSetup.exe", null, apps) == "Google Chrome");
Check("match by product name", AppMatcher.Match("VSCodeUserSetup-x64-1.95.3.exe", "Visual Studio Code", apps) == "Microsoft Visual Studio Code (User)");
Check("match ignores versions", AppMatcher.Match("python-3.12.4-amd64.exe", null, apps) == "Python 3.12.4 (64-bit)");
Check("match SteamSetup", AppMatcher.Match("SteamSetup.exe", null, apps) == "Steam");
Check("no match for unknown", AppMatcher.Match("CoolTool_v2.exe", null, apps) is null);
Check("generic product name ignored", AppMatcher.Match("setup.exe", "Setup", apps) is null);
Check("too short name ignored", AppMatcher.Match("x.exe", null, new[] { "X" }) is null);

// --- Scanner, stomach, engine (real temp folders) ---
var root = Path.Combine(Path.GetTempPath(), "nomi-test-" + Guid.NewGuid().ToString("N"));
var downloads = Path.Combine(root, "Downloads");
Directory.CreateDirectory(downloads);
try
{
    void Make(string name, double daysOld)
    {
        var path = Path.Combine(downloads, name);
        File.WriteAllText(path, "content of " + name);
        var t = DateTime.UtcNow.AddDays(-daysOld);
        File.SetCreationTimeUtc(path, t);
        File.SetLastWriteTimeUtc(path, t);
    }

    Make("old.pdf", 20);
    Make("new.png", 1);
    Make("tool.exe", 9);
    Make("movie.mp4", 50);
    Make("keep.pdf", 30);
    Directory.CreateDirectory(Path.Combine(downloads, "a folder"));

    var log = new NomiLog(Path.Combine(root, "data", "nomi.log"));
    var bin = new FakeBin();
    var stateFile = Path.Combine(root, "data", "state.json");
    var engine = new NomiEngine(downloads, stateFile, log, new FakeChecks { Installed = false, Shortcut = false }, bin);
    engine.SetPinned(Path.Combine(downloads, "keep.pdf"), true);

    var look = engine.Look(DateTime.UtcNow);
    Check("look sees 2 to eat", look.WouldEat.Count == 2, look.WouldEat.Count.ToString());
    Check("look sorts soonest first", look.WouldEat[0].File.Name == "old.pdf");
    Check("look: exe not sure", look.NotSure.Count == 1 && look.NotSure[0].File.Name == "tool.exe");
    Check("look: mp4 no rule", look.NoRule.Count == 1);
    Check("look: pinned is safe", look.Safe.Count == 1 && look.Safe[0].File.Name == "keep.pdf");
    Check("look counts folders", look.Folders == 1);
    Check("look changes nothing", File.Exists(Path.Combine(downloads, "old.pdf")));

    var result = engine.RunCheck(DateTime.UtcNow);
    Check("check ate only the due file", result.Eaten.SequenceEqual(new[] { "old.pdf" }), string.Join(",", result.Eaten));
    Check("eaten file left Downloads", !File.Exists(Path.Combine(downloads, "old.pdf")));
    Check("not-sure exe untouched", File.Exists(Path.Combine(downloads, "tool.exe")));
    Check("pinned file untouched", File.Exists(Path.Combine(downloads, "keep.pdf")));
    Check("no-rule file untouched", File.Exists(Path.Combine(downloads, "movie.mp4")));
    Check("fresh file untouched", File.Exists(Path.Combine(downloads, "new.png")));
    var item = engine.Stomach.Items.Single();
    Check("eaten file is in the stomach", File.Exists(item.StoredPath) && item.StoredPath.Contains(Stomach.FolderName));
    Check("stomach folder not scanned", engine.Look(DateTime.UtcNow).Folders == 1);
    Check("7 days left", Stomach.DaysLeft(item, DateTime.UtcNow) == 7);
    Check("log mentions eating", log.Recent.Any(l => l.Contains("old.pdf") && l.Contains("Eaten.")));
    Check("state saved", File.Exists(stateFile) && AppState.Load(stateFile).Stomach.Count == 1);

    // Rescue puts it back exactly where it was, and pins it.
    var back = engine.Rescue(item.Id);
    Check("rescue returns original path", back == Path.Combine(downloads, "old.pdf"), back);
    Check("rescued file content intact", File.ReadAllText(Path.Combine(downloads, "old.pdf")) == "content of old.pdf");
    Check("rescued file pinned", engine.State.IsPinned(Path.Combine(downloads, "old.pdf")));
    Check("stomach empty after rescue", engine.Stomach.Items.Count == 0);
    Check("rescued file not eaten again", engine.RunCheck(DateTime.UtcNow).Eaten.Count == 0);

    // Let it eat: the user approves a not-sure file.
    var unsure = engine.Look(DateTime.UtcNow).NotSure.Single();
    Check("let it eat works", engine.EatNow(unsure, DateTime.UtcNow) && !File.Exists(Path.Combine(downloads, "tool.exe")));

    // Rescue when the name is taken.
    var toolItem = engine.Stomach.Items.Single(i => i.FileName == "tool.exe");
    File.WriteAllText(Path.Combine(downloads, "tool.exe"), "a new download");
    var renamed = engine.Rescue(toolItem.Id);
    Check("rescue picks a free name", renamed == Path.Combine(downloads, "tool (rescued).exe"), renamed);
    Check("new file with the old name untouched", File.ReadAllText(Path.Combine(downloads, "tool.exe")) == "a new download");

    // After 7 days in the stomach: Recycle Bin.
    engine.SetPinned(Path.Combine(downloads, "old.pdf"), false);
    engine.RunCheck(DateTime.UtcNow);
    var again = engine.Stomach.Items.Single(i => i.FileName == "old.pdf");
    Check("not recycled before 7 days", engine.RunCheck(DateTime.UtcNow.AddDays(6)).SentToRecycleBin == 0);
    bin.Works = false;
    Check("failed recycle keeps the file", engine.RunCheck(DateTime.UtcNow.AddDays(8)).SentToRecycleBin == 0 && File.Exists(again.StoredPath));
    bin.Works = true;
    var later = engine.RunCheck(DateTime.UtcNow.AddDays(8));
    Check("recycled after 7 days", later.SentToRecycleBin == 1 && bin.Received.Contains(again.StoredPath));
    Check("recycled file left the stomach list", engine.Stomach.Items.All(i => i.FileName != "old.pdf"));

    // A brand new engine remembers pins and the stomach.
    engine.SetPinned(Path.Combine(downloads, "new.png"), true);
    var reloaded = new NomiEngine(downloads, stateFile, log, new NoSystemChecks(), bin);
    Check("pins survive a restart", reloaded.State.IsPinned(Path.Combine(downloads, "new.png")));

    // Nothing outside Downloads is eaten.
    var outside = Path.Combine(root, "outside.pdf");
    File.WriteAllText(outside, "x");
    var fake = Nomi.Judge(new FileFacts("outside.pdf", outside, 1, DateTime.UtcNow.AddDays(-30)), DateTime.UtcNow);
    Check("refuses files outside Downloads", !engine.Stomach.Eat(fake, DateTime.UtcNow) && File.Exists(outside));

    var missing = DownloadsScanner.Scan(Path.Combine(root, "nope"), DateTime.UtcNow);
    Check("missing folder is handled", missing.Watching == 0 && missing.Problems.Count == 1);
}
finally
{
    Directory.Delete(root, recursive: true); // the test's own temp folder only
}

Console.WriteLine($"{passed} passed, {failures} failed");
return failures == 0 ? 0 : 1;

sealed class FakeChecks : ISystemChecks
{
    public bool? Installed { get; init; }
    public string? AppName { get; init; }
    public bool? Shortcut { get; init; }
    public void Refresh() { }
    public InstallCheck CheckInstalled(FileFacts file) => new(Installed, AppName);
    public bool? ShortcutPointsTo(string fullPath) => Shortcut;
}

sealed class FakeBin : IRecycleBin
{
    public bool Works { get; set; } = true;
    public List<string> Received { get; } = new();
    public bool Recycle(string fullPath)
    {
        if (!Works) return false;
        Received.Add(fullPath);
        File.Move(fullPath, fullPath + ".recycled"); // stands in for the real Recycle Bin
        return true;
    }
}
