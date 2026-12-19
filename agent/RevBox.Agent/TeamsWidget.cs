#if WINDOWS
using System.Runtime.InteropServices;
#endif

namespace RevBox.Agent;

/// <summary>A meeting for the Teams widget: the current or next calendar event with an online meeting link.</summary>
public sealed record TeamsMeeting(string Title, long Start, long End, string Join, bool Now);

/// <summary>What GET /api/teams answers.</summary>
public sealed record TeamsView(bool Supported, bool Running, bool InCall, string PresenceState, TeamsPresence? Presence, IReadOnlyList<TeamsMeeting> Meetings);

/// <summary>
/// The Teams widget: presence (Graph, <see cref="Microsoft365"/>), whether a call is on (Teams is using the microphone,
/// <see cref="PrivacyMonitor"/>), the current and next online meetings of the calendars, and buttons for the call. Teams has
/// no local control API any more (its third-party API was retired in 2026), so the buttons bring Teams to the front and
/// press its own shortcuts: Ctrl+Shift+M (microphone), Ctrl+Shift+O (camera), Ctrl+Shift+K (raise hand) and
/// Ctrl+Shift+H (leave), then give the front back to the window that had it. Windows only.
/// </summary>
public static class TeamsWidget
{
    public const string WidgetType = "teams";
    internal static readonly Dictionary<string, string> Keys = new(StringComparer.Ordinal)
    {
        ["mute"] = "ctrl+shift+m",
        ["camera"] = "ctrl+shift+o",
        ["hand"] = "ctrl+shift+k",
        ["leave"] = "ctrl+shift+h",
    };

    /// <summary>A Teams widget on an enabled page (or an enabled card of a Smart Stack there).</summary>
    internal static bool Wanted(AgentConfig c) => c.Widgets(enabledPagesOnly: true).Any(w => w.Type == WidgetType);

    /// <summary>Teams' processes: the new Teams and the classic one.</summary>
    internal static bool IsTeams(string? process) =>
        process is not null && (process.Equals("ms-teams", StringComparison.OrdinalIgnoreCase) || process.Equals("Teams", StringComparison.OrdinalIgnoreCase));

    /// <summary>An app name on the microphone that is Teams ("Microsoft Teams", "ms-teams", "Teams").</summary>
    internal static bool IsTeamsApp(string app) => app.Contains("teams", StringComparison.OrdinalIgnoreCase);

    /// <summary>The meeting on now and the next ones with a link (at most 3), from <paramref name="events"/>.</summary>
    internal static List<TeamsMeeting> Meetings(IEnumerable<CalendarEvent> events, long nowMs) =>
        events.Where(e => !e.AllDay && e.Join is not null && e.End > nowMs)
            .OrderBy(e => e.Start).ThenBy(e => e.Title)
            .GroupBy(e => (e.Join, e.Start)).Select(g => g.First()) // the same meeting in two calendars once
            .Take(3)
            .Select(e => new TeamsMeeting(e.Title, e.Start, e.End, e.Join!, e.Start <= nowMs))
            .ToList();

    public static TeamsView View(Microsoft365 m365, CalendarMonitor calendar, PrivacyMonitor privacy)
    {
        var (state, presence) = m365.PresenceView();
        var meetings = Meetings(calendar.Snapshot().Events, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var inCall = privacy.Snapshot()?.MicApps.Any(IsTeamsApp) == true;
#if WINDOWS
        var running = OpenWindows.List().Any(w => IsTeams(w.Process));
        return new(true, running, inCall, state, presence, meetings);
#else
        return new(false, false, inCall, state, presence, meetings);
#endif
    }

    /// <summary>Presses Teams' shortcut for <paramref name="action"/>; null when done, else why not.</summary>
    public static string? Act(AgentConfig c, string? action)
    {
        if (!Wanted(c)) return "Add the Teams widget to a page first";
        if (action is null || !Keys.TryGetValue(action, out var keys)) return "Unknown action";
        if (!OperatingSystem.IsWindows()) return "The Teams buttons need Windows";
#if WINDOWS
        var windows = OpenWindows.List().Where(w => IsTeams(w.Process)).ToList();
        if (windows.Count == 0) return "Teams is not open on the computer";
        // the window in front if it is Teams, else Teams' top window (the meeting window during a call)
        var target = windows.FirstOrDefault(w => w.Front) ?? windows[0];
        var before = GetForegroundWindow();
        if (!target.Front && !WindowsDeckNative.FocusHandle((nint)target.Id)) return "Windows did not let Teams come to the front";
        Thread.Sleep(120);
        var sent = KeySender.SendCombo(KeySender.Parse(keys)[0]);
        if (!target.Front && before != 0 && action != "leave")
        {
            Thread.Sleep(150);
            WindowsDeckNative.FocusHandle(before);
        }
        return sent ? null : "Windows did not take the key press";
#else
        return "The Teams buttons need Windows";
#endif
    }

#if WINDOWS
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
#endif
}
