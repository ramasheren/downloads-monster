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

Verdict JudgeAged(string name, double daysOld) =>
    Nomi.Judge(new FileFacts(name, "/downloads/" + name, 100, now.AddDays(-daysOld)), now);

// --- Kinds ---
Check("pdf is a document", Rules.KindOf("notes.PDF") == FileKind.Document);
Check("ipynb is a document", Rules.KindOf("lecture3.ipynb") == FileKind.Document);
Check("png is an image", Rules.KindOf("shot.png") == FileKind.Image);
Check("msi is an installer", Rules.KindOf("setup.msi") == FileKind.Installer);
Check("dll is a program extension", Rules.KindOf("x.dll") == FileKind.ProgramExtension);
Check("zip has no rule", Rules.KindOf("archive.zip") == FileKind.Other);
Check("mp4 has no rule", Rules.KindOf("video.mp4") == FileKind.Other);
Check("no extension has no rule", Rules.KindOf("README") == FileKind.Other);

// --- Waits ---
Check("installers wait 1 week", Rules.WaitFor(FileKind.Installer) == TimeSpan.FromDays(7));
Check("documents wait 2 weeks", Rules.WaitFor(FileKind.Document) == TimeSpan.FromDays(14));
Check("other never eaten", Rules.WaitFor(FileKind.Other) is null);

// --- Verdicts ---
var doc = JudgeAged("notes.pdf", 3);
Check("fresh doc would be eaten later", doc.Status == VerdictStatus.WouldEat);
Check("fresh doc countdown", doc.Countdown == "eats in 11 days", doc.Countdown);
Check("doc reason says why", doc.Reason == "Document that arrived 3 days ago. Documents get eaten after 2 weeks.", doc.Reason);

var oldImage = JudgeAged("shot.png", 20);
Check("old image is ready", oldImage.Countdown == "ready to eat", oldImage.Countdown);

var almost = JudgeAged("a.txt", 13.5);
Check("half a day left says 1 day", almost.Countdown == "eats in 1 day", almost.Countdown);

var today = JudgeAged("b.txt", 0.2);
Check("arrived today", today.Reason.Contains("arrived today"), today.Reason);

var yesterday = JudgeAged("c.txt", 1.5);
Check("arrived yesterday", yesterday.Reason.Contains("arrived yesterday"), yesterday.Reason);

var installer = JudgeAged("Warframe.Setup.exe", 10);
Check("installer is not sure until checks exist", installer.Status == VerdictStatus.NotSure);
Check("not sure has no countdown", installer.Countdown is null);

var zip = JudgeAged("archive.zip", 100);
Check("zip is never eaten", zip.Status == VerdictStatus.NoRule && zip.EatsAtUtc is null);
Check("zip reason", zip.Reason == "There's no rule for .zip files yet, so I never eat these.", zip.Reason);

// --- Scanner (read-only) ---
var folder = Path.Combine(Path.GetTempPath(), "nomi-test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    void Make(string name, double daysOld)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, "x");
        var t = DateTime.UtcNow.AddDays(-daysOld);
        File.SetCreationTimeUtc(path, t);
        File.SetLastWriteTimeUtc(path, t);
    }

    Make("old.pdf", 20);
    Make("new.png", 1);
    Make("tool.exe", 3);
    Make("movie.mp4", 50);
    Directory.CreateDirectory(Path.Combine(folder, "a folder"));

    var before = Directory.GetFileSystemEntries(folder).OrderBy(x => x).ToArray();
    var result = DownloadsScanner.Scan(folder, DateTime.UtcNow);
    var after = Directory.GetFileSystemEntries(folder).OrderBy(x => x).ToArray();

    Check("scanner changes nothing", before.SequenceEqual(after));
    Check("scanner would eat 2", result.WouldEat.Count == 2, result.WouldEat.Count.ToString());
    Check("scanner sorts soonest first", result.WouldEat[0].File.Name == "old.pdf");
    Check("scanner not sure 1", result.NotSure.Count == 1);
    Check("scanner no rule 1", result.NoRule.Count == 1);
    Check("scanner counts folders", result.Folders == 1);
    Check("scanner ready count", result.ReadyToEat == 1);
    Check("scanner logs summary", result.Log[^1].Contains("Nothing was moved or deleted"));

    var missing = DownloadsScanner.Scan(Path.Combine(folder, "nope"), DateTime.UtcNow);
    Check("missing folder is handled", missing.Watching == 0 && missing.Log.Count == 1);
}
finally
{
    Directory.Delete(folder, recursive: true); // test's own temp folder only
}

Console.WriteLine($"{passed} passed, {failures} failed");
return failures == 0 ? 0 : 1;
