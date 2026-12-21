using System.Text.Json;

namespace RevBox.Agent;

/// <summary>
/// Active breaks (Settings › General › Active breaks): water, stretch and 20-20-20 eye reminders on the phone after that
/// many minutes of use. Time away from the computer (5 minutes without input) counts as a break and starts every
/// reminder over; during a meeting (the calendar) or while the microphone is in use a reminder waits until it ends.
/// </summary>
public sealed class BreakReminders(ConfigStore config, PushStore push) : BackgroundService
{
    internal const int StepSec = 30, AwaySec = 300;
    internal Func<double> IdleSeconds { get; init; } = Idle.Seconds;
    internal Func<bool> Busy { get; init; } = () => MacroFlow.InMeeting?.Invoke() == true || MacroFlow.MicAppsNow?.Invoke().Count > 0;
    private readonly Dictionary<string, int> _used = new() { ["water"] = 0, ["stretch"] = 0, ["eyes"] = 0 };

    /// <summary>One step of <paramref name="sec"/> seconds; returns the reminders that are due now.</summary>
    internal List<string> Step(BreaksConfig b, int sec)
    {
        var due = new List<string>();
        if (!b.Enabled) return due;
        if (IdleSeconds() >= AwaySec) { foreach (var k in _used.Keys.ToList()) _used[k] = 0; return due; }
        var busy = Busy();
        foreach (var (kind, minutes) in new[] { ("water", b.WaterMin), ("stretch", b.StretchMin), ("eyes", b.EyesMin) })
        {
            if (minutes <= 0) continue;
            _used[kind] += sec;
            if (_used[kind] < minutes * 60 || busy) continue;
            _used[kind] = 0;
            due.Add(kind);
        }
        return due;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(StepSec), ct); } catch (OperationCanceledException) { return; }
            foreach (var kind in Step(config.Get().Breaks, StepSec))
                push.Emit("notify", JsonSerializer.SerializeToElement(new
                {
                    title = kind switch { "water" => "Time for some water", "stretch" => "Time to stretch", _ => "Rest your eyes" },
                    text = kind switch { "water" => "Have a glass of water.", "stretch" => "Stand up and stretch for a minute.", _ => "Look at something 6 m away for 20 seconds." },
                    level = "info", wake = true, alert = "break-" + kind,
                }));
        }
    }
}

/// <summary>
/// Lock when the phone goes away (Settings › General › Security): the computer locks once every phone that was calling in
/// has been silent for the chosen time, as when you leave the desk with it in your pocket. It never locks for a phone
/// that was not there, and locks only once per absence.
/// </summary>
public sealed class PhoneAwayLock(ConfigStore config, ILogger<PhoneAwayLock> log) : BackgroundService
{
    internal Func<IReadOnlyCollection<long>> LastSeen { get; init; } = () => PhoneRegistry.All().Select(p => p.LastSeen).ToList();
    internal Action LockNow { get; init; } = Shortcuts.LockComputer;
    private bool _wasHere, _locked;

    /// <summary>One check at <paramref name="nowMs"/>; true when it locked.</summary>
    internal bool Check(PhoneAwayConfig c, long nowMs)
    {
        if (!c.Lock) { _wasHere = false; _locked = false; return false; }
        var seen = LastSeen();
        var newest = seen.Count == 0 ? 0 : seen.Max();
        var here = newest > 0 && nowMs - newest < c.AfterSec * 1000L;
        if (here) { _wasHere = true; _locked = false; return false; }
        if (!_wasHere || _locked || newest == 0) return false;
        _locked = true;
        LockNow();
        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(5), ct); } catch (OperationCanceledException) { return; }
            try { if (Check(config.Get().PhoneAway, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())) log.LogInformation("phone away: the computer was locked"); }
            catch (Exception ex) { log.LogWarning("phone away: {Msg}", ex.Message); }
        }
    }
}

/// <summary>
/// A copy of the settings every day (config.json in the backups folder next to it, the last 30 days), and a way back to
/// one of them from Settings › General › Backups. The copy is the file as saved, secrets included, so it stays on this
/// computer like the settings themselves.
/// </summary>
public sealed class ConfigBackups(ConfigStore config, ILogger<ConfigBackups> log) : BackgroundService
{
    public const int KeepDays = 30;
    internal string Folder => Path.Combine(Path.GetDirectoryName(config.Path) ?? ".", "backups");
    internal static string NameFor(DateTime day) => $"config-{day:yyyy-MM-dd}.json";

    /// <summary>Today's copy, if there is none yet; the oldest beyond <see cref="KeepDays"/> go.</summary>
    internal string? SaveToday(DateTime today)
    {
        if (!File.Exists(config.Path)) return null;
        Directory.CreateDirectory(Folder);
        var target = Path.Combine(Folder, NameFor(today));
        if (!File.Exists(target)) File.Copy(config.Path, target);
        foreach (var old in Directory.GetFiles(Folder, "config-2*.json").OrderByDescending(f => f, StringComparer.Ordinal).Skip(KeepDays))
            try { File.Delete(old); } catch (IOException) { }
        return target;
    }

    public IReadOnlyList<object> List() => !Directory.Exists(Folder) ? [] :
        Directory.GetFiles(Folder, "config-2*.json").OrderByDescending(f => f, StringComparer.Ordinal)
            .Select(f => (object)new { day = Path.GetFileNameWithoutExtension(f)["config-".Length..], size = new FileInfo(f).Length }).ToList();

    /// <summary>Puts the copy of <paramref name="day"/> (yyyy-MM-dd) back; null when done, else why not.</summary>
    public string? Restore(string? day)
    {
        if (day is null || !DateTime.TryParseExact(day, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d))
            return "Pick a day from the list";
        var file = Path.Combine(Folder, NameFor(d));
        if (!File.Exists(file)) return "There is no copy of that day";
        string text;
        try
        {
            text = File.ReadAllText(file);
            if (JsonSerializer.Deserialize<AgentConfig>(text, ConfigStore.ReadOpts) is null) return "That copy is empty";
        }
        catch (Exception ex) when (ex is IOException or JsonException) { return "That copy could not be read"; }
        // today's settings are kept as a copy of their own first, so the restore can be undone
        try { File.Copy(config.Path, Path.Combine(Folder, $"config-before-restore-{DateTime.Now:yyyyMMdd-HHmmss}.json"), true); } catch (IOException) { }
        if (config.Save(text) is { } error) return error;
        log.LogInformation("settings restored from the copy of {Day}", day);
        return null;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { SaveToday(DateTime.Now); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log.LogWarning("backups: {Msg}", ex.Message); }
            try { await Task.Delay(TimeSpan.FromHours(1), ct); } catch (OperationCanceledException) { return; }
        }
    }
}

/// <summary>
/// The "For you" widget's memory: which keys are run, at what hour and with which app in front. Kept in
/// key-usage.json next to the settings (counts only, no texts), and turned into the keys most likely wanted now.
/// </summary>
public sealed class KeyUsage
{
    private readonly string _path;
    private readonly Lock _gate = new();
    private Dictionary<string, int> _counts = new(StringComparer.Ordinal);   // "id|hour|app" → times
    private long _savedAt;
#if WINDOWS
    internal Func<string?> FrontApp { get; init; } = () => FrontWindow.Current()?.Process;
#else
    internal Func<string?> FrontApp { get; init; } = () => null;
#endif

    public KeyUsage(ConfigStore config)
    {
        _path = Path.Combine(Path.GetDirectoryName(config.Path) ?? ".", "key-usage.json");
        try { if (File.Exists(_path)) _counts = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(_path)) ?? _counts; }
        catch (Exception ex) when (ex is IOException or JsonException) { }
    }

    internal static string App(string? process) => (process ?? "").Trim().ToLowerInvariant();

    public void Used(string id, DateTime? at = null)
    {
        var when = at ?? DateTime.Now;
        var key = $"{id}|{when.Hour}|{App(FrontApp())}";
        lock (_gate)
        {
            _counts[key] = _counts.GetValueOrDefault(key) + 1;
            if (_counts.Count > 5000) _counts = _counts.OrderByDescending(kv => kv.Value).Take(4000).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
            var now = Environment.TickCount64;
            if (now - _savedAt < 30_000) return;
            _savedAt = now;
            try { File.WriteAllText(_path, JsonSerializer.Serialize(_counts)); } catch (IOException) { }
        }
    }

    /// <summary>The ids worth showing now, best first: the same app and hour count most, then the hours around it, then the
    /// app alone, then how often a key is used at all.</summary>
    public List<string> Suggest(IEnumerable<string> known, int count, DateTime? at = null)
    {
        var when = at ?? DateTime.Now;
        var app = App(FrontApp());
        var valid = known.ToHashSet(StringComparer.Ordinal);
        var score = new Dictionary<string, double>(StringComparer.Ordinal);
        lock (_gate)
            foreach (var (key, times) in _counts)
            {
                var parts = key.Split('|');
                if (parts.Length != 3 || !valid.Contains(parts[0]) || !int.TryParse(parts[1], out var hour)) continue;
                var gap = Math.Min(Math.Abs(hour - when.Hour), 24 - Math.Abs(hour - when.Hour));
                var w = 1.0 + (parts[2] == app && app.Length > 0 ? 4 : 0) + (gap == 0 ? 3 : gap == 1 ? 1.5 : gap <= 3 ? 0.5 : 0);
                score[parts[0]] = score.GetValueOrDefault(parts[0]) + times * w;
            }
        return score.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(count).Select(kv => kv.Key).ToList();
    }
}

/// <summary>
/// The project timer widget: which client or project the clock runs for, and every finished stretch, kept in
/// time-tracking.json next to the settings and handed out as CSV (Excel opens it) from Settings or the widget.
/// </summary>
public sealed class TimeTracking
{
    public sealed record Entry(string Project, long Start, long End);
    private sealed class State { public string? Running { get; set; } public long Since { get; set; } public List<Entry> Done { get; set; } = []; }
    private readonly string _path;
    private readonly Lock _gate = new();
    private State _s = new();

    public TimeTracking(ConfigStore config)
    {
        _path = Path.Combine(Path.GetDirectoryName(config.Path) ?? ".", "time-tracking.json");
        try { if (File.Exists(_path)) _s = JsonSerializer.Deserialize<State>(File.ReadAllText(_path)) ?? _s; }
        catch (Exception ex) when (ex is IOException or JsonException) { }
    }

    private void Save() { try { File.WriteAllText(_path, JsonSerializer.Serialize(_s)); } catch (IOException) { } }

    /// <summary>Starts the clock for <paramref name="project"/> (stopping the one that ran), or stops it when it already runs for it.</summary>
    public object Toggle(string? project, long? nowMs = null)
    {
        var now = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var name = (project ?? "").Trim();
        if (name.Length is 0 or > 80) return View(now);
        lock (_gate)
        {
            var same = _s.Running == name;
            if (_s.Running is { } r && now > _s.Since) _s.Done.Add(new Entry(r, _s.Since, now));
            _s.Running = same ? null : name;
            _s.Since = same ? 0 : now;
            if (_s.Done.Count > 20000) _s.Done.RemoveRange(0, _s.Done.Count - 20000);
            Save();
            return View(now);
        }
    }

    /// <summary>What runs now and today's minutes for each project.</summary>
    public object View(long? nowMs = null)
    {
        var now = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var dayStart = new DateTimeOffset(DateTime.Today).ToUnixTimeMilliseconds();
        lock (_gate)
        {
            var today = _s.Done.Where(e => e.End > dayStart).GroupBy(e => e.Project)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.End - Math.Max(e.Start, dayStart)));
            if (_s.Running is { } r) today[r] = today.GetValueOrDefault(r) + now - Math.Max(_s.Since, dayStart);
            return new { running = _s.Running, since = _s.Since, today = today.ToDictionary(kv => kv.Key, kv => Math.Round(kv.Value / 60000.0, 1)) };
        }
    }

    /// <summary>Every stretch as CSV: project, date, start, end, minutes (the clock that runs is cut off now).</summary>
    public string Csv(long? nowMs = null)
    {
        var now = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var sb = new System.Text.StringBuilder("Project,Date,Start,End,Minutes\r\n");
        lock (_gate)
        {
            var all = _s.Running is { } r ? _s.Done.Append(new Entry(r, _s.Since, now)) : _s.Done;
            foreach (var e in all)
            {
                var a = DateTimeOffset.FromUnixTimeMilliseconds(e.Start).ToLocalTime();
                var b = DateTimeOffset.FromUnixTimeMilliseconds(e.End).ToLocalTime();
                var project = e.Project.Replace("\"", "\"\"");
                // a leading = + - @ would be a formula in Excel
                if (project.Length > 0 && "=+-@".Contains(project[0])) project = "'" + project;
                sb.Append('"').Append(project).Append("\",").Append(a.ToString("yyyy-MM-dd")).Append(',').Append(a.ToString("HH:mm")).Append(',')
                  .Append(b.ToString("HH:mm")).Append(',').Append(Math.Round((e.End - e.Start) / 60000.0, 1).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("\r\n");
            }
        }
        return sb.ToString();
    }
}
