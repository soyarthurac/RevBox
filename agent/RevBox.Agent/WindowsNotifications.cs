#if WINDOWS
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace RevBox.Agent;

/// <summary>
/// Forwards Windows notifications (the ones in the notification centre) to the panel, for the apps on the allow-list
/// only. It reads nothing while the switch is off or the list is empty, keeps the text in memory only and never logs it.
/// Windows' own listener is used when Windows allows it; otherwise the notification centre's database in the user's own
/// profile is read (read-only).
/// </summary>
public sealed class WindowsNotifications(ConfigStore config, PushStore push, ILogger<WindowsNotifications> log) : BackgroundService
{
    private const int MaxTitle = 200, MaxText = 2000, MaxApp = 100;
    private const int BurstLimit = 10, BurstWindowMs = 10_000;
    private static readonly TimeSpan PollEvery = TimeSpan.FromSeconds(2);

    private readonly HashSet<string> _seen = [];
    // which app sent each notification the phone was given ("win-" + id -> the app's AppUserModelId), so a tap on it in
    // the panel can open that app: only ids sent by this agent, the newest MaxOpenable, in memory only
    private const int MaxOpenable = 200;
    private readonly Dictionary<string, string> _openable = new(StringComparer.Ordinal);
    private readonly Queue<string> _openOrder = new();
    private readonly object _openGate = new();
    private readonly Dictionary<string, Queue<long>> _bursts = new(StringComparer.OrdinalIgnoreCase);
    private bool _primed;
    private volatile string _route = "off";

    /// <summary>How notifications are read now: off, listener (Windows' API) or database.</summary>
    public string Route => _route;

    internal static string DatabasePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Microsoft", "Windows", "Notifications", "wpndatabase.db");

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        UserNotificationListener? listener = null;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var c = config.Get().ComputerNotifications;
                if (!ShouldListen(c)) { Reset(); await Task.Delay(TimeSpan.FromSeconds(5), ct); continue; }
                var items = new List<Item>();
                if (_route != "database")
                {
                    try
                    {
                        listener ??= UserNotificationListener.Current;
                        var access = listener.GetAccessStatus();
                        if (access == UserNotificationListenerAccessStatus.Unspecified)
                            access = await listener.RequestAccessAsync().AsTask(ct).WaitAsync(TimeSpan.FromSeconds(10), ct);
                        if (access == UserNotificationListenerAccessStatus.Allowed)
                        {
                            _route = "listener";
                            foreach (var n in await listener.GetNotificationsAsync(NotificationKinds.Toast).AsTask(ct).WaitAsync(TimeSpan.FromSeconds(5), ct))
                                if (FromListener(n) is { } item) items.Add(item);
                        }
                        else _route = "database";
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // an app without package identity may not get the listener at all: the database still works
                        log.LogDebug("notifications: listener unavailable ({Msg})", ex.Message);
                        _route = "database";
                    }
                }
                if (_route == "database") items.AddRange(FromDatabase());
                Forward(c, items);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogDebug("notifications: {Msg}", ex.Message); }
            await Task.Delay(PollEvery, ct);
        }
    }

    internal static bool ShouldListen(ComputerNotificationsConfig c) => c.Enabled && c.Apps is { Count: > 0 };

    private void Reset()
    {
        _seen.Clear(); _bursts.Clear(); _primed = false;
        if (_route != "off") _route = "off";
    }

    internal sealed record Item(string Id, string App, string AppId, string Title, string Text);

    private static Item? FromListener(UserNotification n)
    {
        string appId = "", app = "";
        try { appId = n.AppInfo.AppUserModelId ?? ""; } catch { }
        try { app = n.AppInfo.DisplayInfo.DisplayName ?? ""; } catch { }
        if (app.Length == 0) app = ToastText.FriendlyApp(appId);
        var binding = n.Notification?.Visual?.GetBinding(KnownNotificationBindings.ToastGeneric);
        var texts = binding?.GetTextElements().Select(t => t.Text ?? "").Where(t => t.Length > 0).ToList() ?? [];
        return new Item($"l{n.Id}", app, appId, texts.FirstOrDefault() ?? "", string.Join("\n", texts.Skip(1)));
    }

    /// <summary>The toasts in the notification centre's database: read-only, newest first.</summary>
    private static IEnumerable<Item> FromDatabase()
    {
        if (!File.Exists(DatabasePath)) yield break;
        var rows = new List<Item>();
        try
        {
            using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Mode = SqliteOpenMode.ReadOnly, Cache = SqliteCacheMode.Shared }.ToString());
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT n.Id, h.PrimaryId, n.Payload FROM Notification n JOIN NotificationHandler h ON h.RecordId = n.HandlerId " +
                              "WHERE n.Type = 'toast' ORDER BY n.Id DESC LIMIT 50";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var appId = r.IsDBNull(1) ? "" : r.GetString(1);
                var payload = r.IsDBNull(2) ? "" : r.GetValue(2) switch { byte[] b => System.Text.Encoding.UTF8.GetString(b), var o => o.ToString() ?? "" };
                var (title, text) = ToastText.Parse(payload);
                rows.Add(new Item($"d{r.GetInt64(0)}", ToastText.FriendlyApp(appId), appId, title, text));
            }
        }
        catch { yield break; }
        foreach (var row in rows) yield return row;
    }

    internal static bool Allows(ComputerNotificationsConfig c, Item item) =>
        ShouldListen(c) && c.Apps.Any(a => a.Equals(item.App, StringComparison.OrdinalIgnoreCase) || a.Equals(item.AppId, StringComparison.OrdinalIgnoreCase));

    private void Forward(ComputerNotificationsConfig c, List<Item> items)
    {
        // the first pass only learns what is already there: switching on does not replay the whole notification centre
        var first = !_primed;
        _primed = true;
        foreach (var item in items.AsEnumerable().Reverse())
        {
            if (!_seen.Add(item.Id) || first) continue;
            if (!Allows(c, item) || item.Title.Length == 0 && item.Text.Length == 0) continue;
            if (!Burst(item.App)) continue;
            Remember("win-" + item.Id, item.AppId);
            push.Emit("notify", JsonSerializer.SerializeToElement(new
            {
                title = Cut(item.Title.Length > 0 ? item.Title : item.App, MaxTitle),
                text = c.TitleOnly ? "" : Cut(item.Text, MaxText),
                app = Cut(item.App, MaxApp),
                source = "computer",
                key = "win-" + item.Id,
            }));
        }
        if (_seen.Count > 2000) _seen.Clear(); // the ids still in the centre are learnt again on the next pass without sending
        if (_seen.Count == 0) _primed = false;
    }

    private void Remember(string key, string appId)
    {
        if (!AppIdShape(appId)) return;
        lock (_openGate)
        {
            if (_openable.TryAdd(key, appId)) _openOrder.Enqueue(key);
            while (_openOrder.Count > MaxOpenable) _openable.Remove(_openOrder.Dequeue());
        }
    }

    /// <summary>An AppUserModelId as Windows writes them (Microsoft.Teams, MSTeams_8wekyb3d8bbwe!MSTeams, a path-like id):
    /// letters, digits and . _ - ! \ : { } only, so it can never add arguments to the command that opens it.</summary>
    internal static bool AppIdShape(string? appId) =>
        appId is { Length: > 0 and <= 300 } && appId.All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '_' or '-' or '!' or '\\' or ':' or '{' or '}' or ' ');

    /// <summary>
    /// Opens on this computer the app that sent a notification the phone was given (the panel's Open on the tap of one).
    /// Windows does not let another program press a toast, so the app itself is opened (or brought to the front) through
    /// its AppUserModelId, as the Start menu does. Null when done, else why not.
    /// </summary>
    public string? Open(string? key)
    {
        string? appId;
        lock (_openGate) appId = key is not null && _openable.TryGetValue(key, out var a) ? a : null;
        if (appId is null) return "That notification can no longer be opened";
        try
        {
            var start = new System.Diagnostics.ProcessStartInfo("explorer.exe") { UseShellExecute = false };
            start.ArgumentList.Add(@"shell:AppsFolder\" + appId);
            System.Diagnostics.Process.Start(start)?.Dispose();
            return null;
        }
        catch (Exception ex)
        {
            log.LogInformation("notifications: an app could not be opened ({Type})", ex.GetType().Name);
            return "The app could not be opened on the computer";
        }
    }

    private bool Burst(string app)
    {
        var now = Environment.TickCount64;
        if (!_bursts.TryGetValue(app, out var times)) _bursts[app] = times = new Queue<long>();
        while (times.Count > 0 && now - times.Peek() > BurstWindowMs) times.Dequeue();
        if (times.Count >= BurstLimit) return false;
        times.Enqueue(now);
        return true;
    }

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..max];

    /// <summary>
    /// The apps that have sent notifications on this computer (names only, never a notification's text), for the settings
    /// page's "add an app" list.
    /// </summary>
    public static IReadOnlyList<string> KnownApps()
    {
        var apps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(DatabasePath)) return [];
            using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Mode = SqliteOpenMode.ReadOnly, Cache = SqliteCacheMode.Shared }.ToString());
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT h.PrimaryId FROM NotificationHandler h JOIN Notification n ON n.HandlerId = h.RecordId";
            using var r = cmd.ExecuteReader();
            while (r.Read()) if (!r.IsDBNull(0) && ToastText.FriendlyApp(r.GetString(0)) is { Length: > 0 } name) apps.Add(name);
        }
        catch { }
        return apps.ToList();
    }
}
#endif
