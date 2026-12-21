namespace RevBox.Agent;

/// <summary>An event of the day for the My day widget: the calendars' timed events that have not ended yet.</summary>
public sealed record MyDayEvent(string Title, long Start, long End, string? Location, string Calendar, string Color, string? Join)
{
    /// <summary>The organizer's name when "I'm running late" can be sent to them (someone else's meeting, Mail.Send granted).</summary>
    public string? LateTo { get; init; }
}

/// <summary>The mail part of GET /api/myday: whether Outlook is on and read, the unread count and the newest unread messages.</summary>
public sealed record MyDayMailView(string State, int Unread, IReadOnlyList<MyDayMail> Items);

/// <summary>What GET /api/myday answers (the tasks come from /api/mstodo, as for the To Do widget).</summary>
public sealed record MyDayView(IReadOnlyList<MyDayEvent> Events, MyDayMailView Mail, string PresenceState, TeamsPresence? Presence, bool CanSetPresence);

/// <summary>
/// The My day widget: one look at the day from the Microsoft 365 sign-in (Settings › General › Microsoft 365) and the
/// calendars: the next meetings with their Join links, the newest unread mail (sender and subject, never the text), the
/// open To Do tasks and the Teams status, which it can also change when its own switch is on. The agent reads only what a
/// widget on an enabled page shows: the mail list only for a widget with "mail" on, the tasks only with "tasks" on.
/// </summary>
public static class MyDay
{
    public const string WidgetType = "myday";
    internal const int MaxEvents = 6;

    /// <summary>A My day widget on an enabled page (or an enabled card of a Smart Stack there).</summary>
    internal static bool Wanted(AgentConfig c) => c.Widgets(enabledPagesOnly: true).Any(w => w.Type == WidgetType);

    /// <summary>This widget is a My day widget that shows the To Do tasks (on unless switched off).</summary>
    internal static bool ShowsTasks(WidgetConfig w) => w.Type == WidgetType && w.Bool("tasks") != false;

    /// <summary>A My day widget on an enabled page shows the mail list (on unless switched off).</summary>
    internal static bool ListsMail(AgentConfig c) => c.Widgets(enabledPagesOnly: true).Any(w => w.Type == WidgetType && w.Bool("mail") != false);

    /// <summary>The timed events of today and tomorrow that have not ended, soonest first, the same meeting once.</summary>
    internal static List<MyDayEvent> Events(IEnumerable<CalendarEvent> events, long nowMs, long untilMs) =>
        events.Where(e => !e.AllDay && e.End > nowMs && e.Start < untilMs)
            .OrderBy(e => e.Start).ThenBy(e => e.Title, StringComparer.Ordinal)
            .GroupBy(e => (e.Title, e.Start)).Select(g => g.OrderBy(e => e.Join is null ? 1 : 0).First())
            .Take(MaxEvents)
            .Select(e => new MyDayEvent(e.Title, e.Start, e.End, e.Location, e.Calendar, e.Color, e.Join))
            .ToList();

    /// <summary>The end of tomorrow on this computer's clock, as Unix milliseconds.</summary>
    internal static long EndOfTomorrow(DateTimeOffset now)
    {
        var local = now.ToLocalTime();
        var midnight = new DateTimeOffset(local.Date, local.Offset);
        return midnight.AddDays(2).ToUnixTimeMilliseconds();
    }

    public static MyDayView View(AgentConfig c, Microsoft365 m365, CalendarMonitor calendar)
    {
        var now = DateTimeOffset.UtcNow;
        var events = Events(calendar.Snapshot().Events, now.ToUnixTimeMilliseconds(), EndOfTomorrow(now));
        if (m365.CanSendLate()) events = events.Select(e => e with { LateTo = m365.OrganizerOf(e.Start, e.Title) }).ToList();
        var mail = !c.MsTodo.Outlook ? new MyDayMailView("off", 0, [])
            : m365.Mail is not { } box ? new MyDayMailView("loading", 0, [])
            : box.State != MailMonitor.Ok ? new MyDayMailView(box.ErrorKind == "auth" ? "signIn" : "error", 0, [])
            : new MyDayMailView("ok", box.Unread, m365.Messages);
        var (state, presence) = m365.PresenceView();
        return new(events, mail, state, presence, m365.CanSetPresence());
    }
}
