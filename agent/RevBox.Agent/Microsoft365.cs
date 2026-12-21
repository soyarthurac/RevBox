using System.Globalization;
using System.Text.Json.Nodes;

namespace RevBox.Agent;

/// <summary>An unread message for the My day widget: who sent it, its subject and when (never its text).</summary>
public sealed record MyDayMail(string Id, string From, string Subject, long At, bool Focused)
{
    /// <summary>Outlook on the web's link to the message, opened on this computer by a tap; never sent to the phone.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string? Link { get; init; }
}

/// <summary>Teams presence as Microsoft Graph gives it: availability (Available, Busy, DoNotDisturb, Away…) and activity (InACall, Presenting…).</summary>
public sealed record TeamsPresence(string Availability, string Activity);

/// <summary>
/// Outlook and Teams presence through the Microsoft sign-in of Settings › General › Microsoft 365 (the To Do sign-in,
/// <see cref="MsTodoService"/>), each off by default:
///  - Outlook: the inbox's unread count (a "Outlook" account in the Mail widget) and the next two weeks of the calendar (a
///    calendar named "Outlook" in the calendar widgets, with each online meeting's Join link). Read every 2 minutes.
///  - Teams presence: the user's availability, every 30 seconds while a Teams widget is on an enabled page.
/// Only counts, event titles, times, places and meeting links are read. A My day widget that shows the mail list also reads
/// the newest unread messages' sender and subject (never their text); the Teams status is changed only from that widget,
/// with its own switch (<see cref="MsTodoConfig.PresenceWrite"/>).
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
    private volatile IReadOnlyList<MyDayMail> _messages = [];
    internal const int MaxMessages = 15;
    private DateTimeOffset _nextOutlook = DateTimeOffset.MinValue, _nextPresence = DateTimeOffset.MinValue;
    private int _outlookFailures, _presenceFailures;

    /// <summary>The Outlook calendar's events, for <see cref="CalendarMonitor"/>; empty while Outlook is off.</summary>
    public IReadOnlyList<CalendarEvent> Events => config.Get().MsTodo.Outlook ? _events : [];

    /// <summary>The Outlook inbox as a Mail widget account; null while Outlook is off.</summary>
    public MailAccountStatus? Mail => config.Get().MsTodo.Outlook ? _mail : null;

    /// <summary>The newest unread inbox messages for the My day widget; empty while Outlook is off or no widget lists them.</summary>
    public IReadOnlyList<MyDayMail> Messages => config.Get().MsTodo.Outlook ? _messages : [];

    /// <summary>Opens a message the phone was given in Outlook on the web on this computer; null when done, else why not.</summary>
    public string? OpenMessage(string? id, Action<Uri>? opener = null)
    {
        if (string.IsNullOrEmpty(id) || Messages.FirstOrDefault(m => m.Id == id) is not { Link: { } link }
            || !Uri.TryCreate(link, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return "That message is no longer in the list";
        try { (opener ?? FeedMonitor.OpenInBrowser)(uri); }
        catch (Exception ex) { log.LogWarning("microsoft365: could not open a message: {Msg}", ex.GetType().Name); return "Could not open Outlook on the computer"; }
        return null;
    }

    /// <summary>The availabilities the My day widget may set, with the activity Graph wants beside each.</summary>
    internal static readonly Dictionary<string, string> SettableStatus = new(StringComparer.Ordinal)
    {
        ["Available"] = "Available", ["Busy"] = "Busy", ["DoNotDisturb"] = "DoNotDisturb",
        ["BeRightBack"] = "BeRightBack", ["Away"] = "Away", ["Offline"] = "OffWork",
    };

    /// <summary>Whether the My day widget may change the Teams status: its switch is on and Microsoft granted it.</summary>
    public bool CanSetPresence()
    {
        var c = config.Get().MsTodo;
        return c.Presence && c.PresenceWrite && todo.Allows(MsTodoService.PresenceWriteScope);
    }

    /// <summary>
    /// Sets the Teams status for 8 hours (<paramref name="availability"/> one of <see cref="SettableStatus"/>), or "reset"
    /// gives it back to Teams. From the panel only while a My day widget is on a page; a shortcut (builtin:teams-status,
    /// which a rule can run) needs only the switch. Null when done, else why not.
    /// </summary>
    public async Task<string?> SetPresence(string? availability, CancellationToken ct, bool fromShortcut = false)
    {
        if (!fromShortcut && !MyDay.Wanted(config.Get())) return "Add the My day widget to a page first";
        // a shortcut's argument is typed by hand: donotdisturb or Reset count too
        if (availability is not null && availability != "reset" && !SettableStatus.ContainsKey(availability))
            availability = availability.Equals("reset", StringComparison.OrdinalIgnoreCase) ? "reset"
                : SettableStatus.Keys.FirstOrDefault(k => k.Equals(availability, StringComparison.OrdinalIgnoreCase)) ?? availability;
        if (!CanSetPresence()) return "Turn on \"Change my Teams status from the panel\" in Settings › General › Microsoft To Do and sign in again";
        try
        {
            if (availability == "reset")
                await todo.GraphPost(MsTodoService.GraphRoot + "v1.0/me/presence/clearUserPreferredPresence", new JsonObject(), ct);
            else if (availability is not null && SettableStatus.TryGetValue(availability, out var activity))
                await todo.GraphPost(MsTodoService.GraphRoot + "v1.0/me/presence/setUserPreferredPresence",
                    new JsonObject { ["availability"] = availability, ["activity"] = activity, ["expirationDuration"] = "PT8H" }, ct);
            else return "Unknown status";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            log.LogInformation("microsoft365: presence not changed: {Msg}", MsTodoService.UserError(ex));
            return MsTodoService.UserError(ex);
        }
        _nextPresence = DateTimeOffset.MinValue; // read it back at the next turn (5 s)
        return null;
    }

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
            _messages = [];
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

        if (!c.Presence || !(TeamsWidget.Wanted(cfg) || MyDay.Wanted(cfg)) || !todo.Allows(MsTodoService.PresenceScope))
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

        // the My day widget's list: the newest unread messages' sender and subject, only while such a widget shows them
        if (unread > 0 && MyDay.ListsMail(config.Get()))
        {
            var list = await todo.GraphGet(MsTodoService.GraphRoot + "v1.0/me/mailFolders/inbox/messages?$filter=" + Uri.EscapeDataString("isRead eq false")
                + "&$top=" + MaxMessages + "&$select=id,subject,from,receivedDateTime,webLink,inferenceClassification", ct);
            _messages = (list?["value"] as JsonArray ?? []).OfType<JsonObject>().Select(Message).OfType<MyDayMail>()
                .OrderByDescending(m => m.At).ToList();
        }
        else _messages = [];

        var from = now.UtcDateTime.Date.AddDays(-1);
        var to = from.AddDays(DaysAhead + 1);
        var url = MsTodoService.GraphRoot + "v1.0/me/calendarView?startDateTime=" + Uri.EscapeDataString(from.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture))
            + "&endDateTime=" + Uri.EscapeDataString(to.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture))
            + "&$select=subject,start,end,isAllDay,isCancelled,location,onlineMeeting,organizer,isOrganizer&$orderby=start/dateTime&$top=100";
        var events = new List<CalendarEvent>();
        var organizers = new Dictionary<string, (string Address, string Name)>(StringComparer.Ordinal);
        for (var page = 0; page < 5 && url is not null; page++)
        {
            var body = await todo.GraphGet(url, ct, "outlook.timezone=\"UTC\"");
            foreach (var item in (body?["value"] as JsonArray ?? []).OfType<JsonObject>())
                if (Event(item) is { } e)
                {
                    events.Add(e);
                    // who to tell "I'm running late": the organizer of a meeting someone else set up
                    if (!(item["isOrganizer"] is JsonValue mine && mine.TryGetValue<bool>(out var own) && own)
                        && Word(item["organizer"]?["emailAddress"]?["address"]) is { } address && address.Contains('@') && address.Length < 200)
                        organizers[LateKey(e.Start, e.Title)] = (address, MsTodoService.Clean(Word(item["organizer"]?["emailAddress"]?["name"])) ?? address);
                }
            url = Word(body?["@odata.nextLink"]) is { } next && next.StartsWith(MsTodoService.GraphRoot, StringComparison.Ordinal) ? next : null;
        }
        _events = events.OrderBy(e => e.Start).ToList();
        _organizers = organizers;
    }

    private Dictionary<string, (string Address, string Name)> _organizers = new(StringComparer.Ordinal);
    internal static string LateKey(long start, string title) => start.ToString(CultureInfo.InvariantCulture) + "|" + title;

    /// <summary>Whether the My day widget may send "I'm running late": its switch is on and Microsoft granted Mail.Send.</summary>
    public bool CanSendLate() { var c = config.Get().MsTodo; return c.Outlook && c.MailSend && todo.Allows(MsTodoService.MailSendScope); }

    /// <summary>The organizer of the meeting that starts at <paramref name="start"/> with this title, if someone else set it up.</summary>
    public string? OrganizerOf(long start, string? title) => title is not null && _organizers.TryGetValue(LateKey(start, title), out var o) ? o.Name : null;

    /// <summary>
    /// "I'm running late": a short mail, with the text the phone worded in its language, to the organizer of one of
    /// today's meetings (only one the agent read from the calendar, and only someone else's). Null when sent, else why not.
    /// </summary>
    public async Task<string?> SendLate(long start, string? title, string? text, CancellationToken ct)
    {
        if (!CanSendLate()) return "Turn on \"Tell the organizer I'm running late\" in Settings › General › Microsoft To Do and sign in again";
        if (title is null || !_organizers.TryGetValue(LateKey(start, title), out var to)) return "That meeting has no organizer to tell";
        var body = MsTodoService.Clean(text) ?? "";
        if (body.Length is 0 or > 500) return "The message is empty or too long";
        try
        {
            await todo.GraphPost(MsTodoService.GraphRoot + "v1.0/me/sendMail", new JsonObject
            {
                ["message"] = new JsonObject
                {
                    ["subject"] = (body.Length > 60 ? body[..60] + "…" : body) + " · " + title,
                    ["body"] = new JsonObject { ["contentType"] = "Text", ["content"] = body },
                    ["toRecipients"] = new JsonArray(new JsonObject { ["emailAddress"] = new JsonObject { ["address"] = to.Address, ["name"] = to.Name } }),
                },
                ["saveToSentItems"] = true,
            }, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { log.LogInformation("microsoft365: late mail not sent: {Msg}", MsTodoService.UserError(ex)); return MsTodoService.UserError(ex); }
        return null;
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

    /// <summary>One inbox message as the My day widget shows it; null without an id.</summary>
    internal static MyDayMail? Message(JsonObject item)
    {
        if (Word(item["id"]) is not { } id || !MsTodoService.IsId(id)) return null;
        var from = MsTodoService.Clean(Word(item["from"]?["emailAddress"]?["name"])) ?? MsTodoService.Clean(Word(item["from"]?["emailAddress"]?["address"])) ?? "…";
        var subject = MsTodoService.Clean(Word(item["subject"])) ?? "";
        var at = DateTimeOffset.TryParse(Word(item["receivedDateTime"]), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t) ? t.ToUnixTimeMilliseconds() : 0;
        var link = Word(item["webLink"]) is { } l && l.StartsWith("https://", StringComparison.Ordinal) ? l : null;
        return new MyDayMail(id, from, subject, at, Word(item["inferenceClassification"]) != "other") { Link = link };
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
