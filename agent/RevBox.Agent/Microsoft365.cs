using System.Globalization;
using System.Text.Json.Nodes;

namespace RevBox.Agent;

/// <summary>Teams presence as Microsoft Graph gives it: availability (Available, Busy, DoNotDisturb, Away…) and activity (InACall, Presenting…).</summary>
public sealed record TeamsPresence(string Availability, string Activity);

/// <summary>
/// Outlook and Teams presence through the Microsoft sign-in of Settings › General › Microsoft 365 (the To Do sign-in,
/// <see cref="MsTodoService"/>), each off by default:
///  - Outlook: the inbox's unread count (a "Outlook" account in the Mail widget) and the next two weeks of the calendar (a
///    calendar named "Outlook" in the calendar widgets, with each online meeting's Join link). Read every 2 minutes.
///  - Teams presence: the user's availability, every 30 seconds while a Teams widget is on an enabled page.
/// Only counts, event titles, times, places and meeting links are read: never a message's subject, sender or text.
/// </summary>
public sealed class Microsoft365(MsTodoService todo, ConfigStore config, ILogger<Microsoft365> log) : BackgroundService
{
    internal const string Name = "Outlook";
    internal const string Color = "#0078d4";
    internal const int DaysAhead = 14;
    internal static readonly TimeSpan OutlookEvery = TimeSpan.FromMinutes(2);
    internal static readonly TimeSpan PresenceEvery = TimeSpan.FromSeconds(30);
    private static readonly string Source = CalendarEvent.SourceOf("microsoft365:outlook");

    private volatile IReadOnlyList<CalendarEvent> _events = [];
    private volatile MailAccountStatus? _mail;
    private volatile TeamsPresence? _presence;
    private DateTimeOffset _nextOutlook = DateTimeOffset.MinValue, _nextPresence = DateTimeOffset.MinValue;
    private int _outlookFailures, _presenceFailures;

    /// <summary>The Outlook calendar's events, for <see cref="CalendarMonitor"/>; empty while Outlook is off.</summary>
    public IReadOnlyList<CalendarEvent> Events => config.Get().MsTodo.Outlook ? _events : [];

    /// <summary>The Outlook inbox as a Mail widget account; null while Outlook is off.</summary>
    public MailAccountStatus? Mail => config.Get().MsTodo.Outlook ? _mail : null;

    /// <summary>The Teams presence, and why there is none: "off", "signIn", "moreAccess" or "ok".</summary>
    public (string State, TeamsPresence? Presence) PresenceView()
    {
        var c = config.Get().MsTodo;
        if (!c.Presence) return ("off", null);
        if (!todo.Allows("Tasks.ReadWrite")) return ("signIn", null);
        if (!todo.Allows(MsTodoService.PresenceScope)) return ("moreAccess", null);
        return ("ok", _presence);
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Tick(DateTimeOffset.UtcNow, ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) { log.LogWarning("microsoft365: {Msg}", ex.GetType().Name); }
            try { await Wake.Delay(TimeSpan.FromSeconds(5), ct); } catch (OperationCanceledException) { return; }
        }
    }

    internal async Task Tick(DateTimeOffset now, CancellationToken ct)
    {
        var cfg = config.Get();
        var c = cfg.MsTodo;
        if (!c.Outlook || !todo.Allows(MsTodoService.OutlookScope))
        {
            _events = [];
            _mail = c.Outlook ? new MailAccountStatus(Name, MailMonitor.Error, "auth", 0, [], null) : null;
            _nextOutlook = DateTimeOffset.MinValue;
        }
        else if (now >= _nextOutlook)
        {
            try
            {
                await ReadOutlook(now, ct);
                _outlookFailures = 0;
                _nextOutlook = now + OutlookEvery;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                _outlookFailures++;
                _nextOutlook = now + SteamMonitor.RateLimitDelay(_outlookFailures, null);
                if (_mail is { } kept) _mail = kept with { State = MailMonitor.Error, ErrorKind = ex is MsTodoException { Auth: true } ? "auth" : "network" };
                log.LogInformation("microsoft365: outlook: {Msg}", MsTodoService.UserError(ex));
            }
        }

        if (!c.Presence || !TeamsWidget.Wanted(cfg) || !todo.Allows(MsTodoService.PresenceScope))
        {
            _presence = null;
            _nextPresence = DateTimeOffset.MinValue;
        }
        else if (now >= _nextPresence)
        {
            try
            {
                var p = await todo.GraphGet(MsTodoService.GraphRoot + "v1.0/me/presence", ct);
                _presence = new(Word(p?["availability"]) ?? "PresenceUnknown", Word(p?["activity"]) ?? "PresenceUnknown");
                _presenceFailures = 0;
                _nextPresence = now + PresenceEvery;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                _presenceFailures++;
                _nextPresence = now + SteamMonitor.RateLimitDelay(_presenceFailures, null);
                _presence = null;
                log.LogInformation("microsoft365: presence: {Msg}", MsTodoService.UserError(ex));
            }
        }
    }

    private async Task ReadOutlook(DateTimeOffset now, CancellationToken ct)
    {
        var inbox = await todo.GraphGet(MsTodoService.GraphRoot + "v1.0/me/mailFolders/inbox?$select=unreadItemCount", ct);
        var unread = (int)Math.Clamp(inbox?["unreadItemCount"] is JsonValue v && v.TryGetValue<long>(out var n) ? n : 0, 0, 1_000_000);
        _mail = new MailAccountStatus(Name, MailMonitor.Ok, null, unread, [new MailFolderCount("Inbox", unread)], now.ToUnixTimeMilliseconds());

        var from = now.UtcDateTime.Date.AddDays(-1);
        var to = from.AddDays(DaysAhead + 1);
        var url = MsTodoService.GraphRoot + "v1.0/me/calendarView?startDateTime=" + Uri.EscapeDataString(from.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture))
            + "&endDateTime=" + Uri.EscapeDataString(to.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture))
            + "&$select=subject,start,end,isAllDay,isCancelled,location,onlineMeeting&$orderby=start/dateTime&$top=100";
        var events = new List<CalendarEvent>();
        for (var page = 0; page < 5 && url is not null; page++)
        {
            var body = await todo.GraphGet(url, ct, "outlook.timezone=\"UTC\"");
            foreach (var item in (body?["value"] as JsonArray ?? []).OfType<JsonObject>())
                if (Event(item) is { } e) events.Add(e);
            url = Word(body?["@odata.nextLink"]) is { } next && next.StartsWith(MsTodoService.GraphRoot, StringComparison.Ordinal) ? next : null;
        }
        _events = events.OrderBy(e => e.Start).ToList();
    }

    /// <summary>One calendarView item (times in UTC, as asked with Prefer: outlook.timezone) as a calendar event; null when cancelled or unreadable.</summary>
    internal static CalendarEvent? Event(JsonObject item)
    {
        if (item["isCancelled"] is JsonValue cancelled && cancelled.TryGetValue<bool>(out var c) && c) return null;
        var allDay = item["isAllDay"] is JsonValue a && a.TryGetValue<bool>(out var d) && d;
        if (Time(item["start"], allDay) is not { } start || Time(item["end"], allDay) is not { } end || end < start) return null;
        var title = MsTodoService.Clean(Word(item["subject"])) ?? "…";
        var location = MsTodoService.Clean(Word(item["location"]?["displayName"]));
        var join = Word(item["onlineMeeting"]?["joinUrl"]) is { } link ? Ics.MeetingLink([link]) : null;
        return new CalendarEvent(title, start, end, allDay, location, Name, Color) { Source = Source, Join = join };
    }

    /// <summary>A dateTimeTimeZone in UTC as Unix milliseconds; an all-day event's day as UTC midnight, as the ICS reader has it.</summary>
    internal static long? Time(JsonNode? node, bool allDay)
    {
        if (Word(node?["dateTime"]) is not { Length: >= 19 } text) return null;
        if (!DateTime.TryParseExact(text[..19], "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t))
            return null;
        if (allDay) t = t.Date;
        return new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
    }

    private static string? Word(JsonNode? value) => value is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
}
