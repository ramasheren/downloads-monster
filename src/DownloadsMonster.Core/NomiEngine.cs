namespace DownloadsMonster.Core;

/// <summary>What happened during one regular check.</summary>
public sealed record CheckResult(ScanResult Scan, IReadOnlyList<string> Eaten, int SentToRecycleBin);

/// <summary>
/// Ties it all together: looks at Downloads, eats files whose time is up, sends 7-day-old
/// stomach files to the Recycle Bin, and remembers pins. All methods are thread-safe.
/// </summary>
public sealed class NomiEngine
{
    private readonly object _gate = new();
    private readonly string _stateFile;
    private readonly ISystemChecks _checks;
    private readonly IRecycleBin _bin;

    public NomiEngine(string downloads, string stateFile, NomiLog log, ISystemChecks checks, IRecycleBin bin)
    {
        Downloads = downloads;
        _stateFile = stateFile;
        Log = log;
        _checks = checks;
        _bin = bin;
        State = AppState.Load(stateFile);
        Stomach = new Stomach(downloads, State, log);
    }

    public string Downloads { get; }
    public NomiLog Log { get; }
    public AppState State { get; }
    public Stomach Stomach { get; }

    public ScanResult Look(DateTime nowUtc)
    {
        lock (_gate) return DownloadsScanner.Scan(Downloads, nowUtc, _checks, State);
    }

    /// <summary>The regular check: eat what's due, recycle what's been in the stomach 7 days.</summary>
    public CheckResult RunCheck(DateTime nowUtc)
    {
        lock (_gate)
        {
            var scan = DownloadsScanner.Scan(Downloads, nowUtc, _checks, State);
            foreach (var problem in scan.Problems) Log.Add(problem);

            var eaten = new List<string>();
            foreach (var verdict in scan.Due(nowUtc).ToList())
                if (Stomach.Eat(verdict, nowUtc)) eaten.Add(verdict.File.Name);

            var recycled = Stomach.SendOldToRecycleBin(nowUtc, _bin);
            Save();

            if (eaten.Count > 0)
                scan = DownloadsScanner.Scan(Downloads, nowUtc, _checks, State);

            Log.Add($"Checked Downloads: ate {eaten.Count}, {scan.WouldEat.Count} will be eaten later, " +
                    $"{scan.NotSure.Count} I'm not sure about, {recycled} sent to the Recycle Bin.");
            return new CheckResult(scan, eaten, recycled);
        }
    }

    /// <summary>The user said "Let it eat" for a file Nomi wasn't sure about.</summary>
    public bool EatNow(Verdict verdict, DateTime nowUtc)
    {
        lock (_gate)
        {
            var approved = verdict with { Reason = "You said I can eat it." };
            var ok = Stomach.Eat(approved, nowUtc);
            Save();
            return ok;
        }
    }

    public void SetPinned(string fullPath, bool pinned)
    {
        lock (_gate)
        {
            State.SetPinned(fullPath, pinned);
            Save();
            Log.Add(pinned
                ? $"{Path.GetFileName(fullPath)}: pinned. I'll never eat it."
                : $"{Path.GetFileName(fullPath)}: unpinned. Normal rules apply again.");
        }
    }

    public string? Rescue(string id)
    {
        lock (_gate)
        {
            var result = Stomach.Rescue(id);
            if (result is not null)
            {
                // You rescued it because you want it: pin it so I don't eat it again on the next check.
                State.SetPinned(result, true);
                Log.Add($"{Path.GetFileName(result)}: pinned, since you rescued it.");
            }
            Save();
            return result;
        }
    }

    public int RescueAll()
    {
        lock (_gate)
        {
            var n = 0;
            foreach (var item in State.Stomach.ToList())
            {
                var result = Stomach.Rescue(item.Id);
                if (result is null) continue;
                State.SetPinned(result, true);
                n++;
            }
            Save();
            return n;
        }
    }

    private void Save()
    {
        try { State.Save(_stateFile); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Add($"I couldn't save my notes. ({ex.Message})");
        }
    }
}
