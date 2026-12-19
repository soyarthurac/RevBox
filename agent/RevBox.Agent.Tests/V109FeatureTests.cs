using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace RevBox.Agent.Tests;

/// <summary>1.0.9: Microsoft 365 scopes and Outlook events, the Teams widget's meetings, automatic pages and computer alerts.</summary>
public sealed class V109FeatureTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "revbox-v109-" + Guid.NewGuid().ToString("N"));

    public V109FeatureTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void Scope_follows_the_switches_and_old_sign_ins_cover_only_to_do()
    {
        Assert.Equal("Tasks.ReadWrite offline_access", MsTodoService.ScopeFor(new MsTodoConfig()));
        var all = MsTodoService.ScopeFor(new MsTodoConfig { Outlook = true, Presence = true });
        Assert.Equal("Tasks.ReadWrite Mail.Read Calendars.Read Presence.Read offline_access", all);
        Assert.True(MsTodoService.Covers(null, "Tasks.ReadWrite offline_access"));
        Assert.False(MsTodoService.Covers(null, all));
        // Microsoft answers with its own order, letter case and sometimes Graph's URL prefix, plus openid and profile
        Assert.True(MsTodoService.Covers("openid profile https://graph.microsoft.com/mail.read Calendars.Read tasks.readwrite Presence.Read", all));
        Assert.False(MsTodoService.Covers("Tasks.ReadWrite Mail.Read", MsTodoService.ScopeFor(new MsTodoConfig { Outlook = true })));
    }

    [Fact]
    public void Outlook_events_read_utc_times_all_day_days_and_only_meeting_links()
    {
        var e = Microsoft365.Event(JsonNode.Parse("""
            {"subject":"Weekly sync","isAllDay":false,"isCancelled":false,
             "start":{"dateTime":"2026-12-19T15:00:00.0000000","timeZone":"UTC"},"end":{"dateTime":"2026-12-19T15:30:00.0000000","timeZone":"UTC"},
             "location":{"displayName":"Room 2"},"onlineMeeting":{"joinUrl":"https://teams.microsoft.com/l/meetup-join/abc"}}
            """)!.AsObject());
        Assert.NotNull(e);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 15, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(), e!.Start);
        Assert.Equal(30 * 60_000, e.End - e.Start);
        Assert.Equal("Room 2", e.Location);
        Assert.Equal("Outlook", e.Calendar);
        Assert.Equal("https://teams.microsoft.com/l/meetup-join/abc", e.Join);

        var day = Microsoft365.Event(JsonNode.Parse("""
            {"subject":"Holiday","isAllDay":true,"start":{"dateTime":"2026-12-24T06:00:00"},"end":{"dateTime":"2026-12-25T06:00:00"},
             "onlineMeeting":{"joinUrl":"https://evil.example.com/x"}}
            """)!.AsObject());
        Assert.True(day!.AllDay);
        Assert.Equal(new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(), day.Start);
        Assert.Null(day.Join);

        Assert.Null(Microsoft365.Event(JsonNode.Parse("""{"subject":"x","isCancelled":true,"start":{"dateTime":"2026-12-19T15:00:00"},"end":{"dateTime":"2026-12-19T16:00:00"}}""")!.AsObject()));
    }

    [Fact]
    public void Teams_meetings_are_the_current_and_next_ones_with_a_link_once_each()
    {
        const long now = 1_000_000_000;
        CalendarEvent Ev(string title, long start, long end, string? join, bool allDay = false, string cal = "Outlook") =>
            new(title, start, end, allDay, null, cal, "#000") { Join = join };
        var list = TeamsWidget.Meetings([
            Ev("Over", now - 7_200_000, now - 3_600_000, "https://teams.microsoft.com/a"),
            Ev("No link", now + 60_000, now + 120_000, null),
            Ev("Later", now + 7_200_000, now + 9_000_000, "https://teams.microsoft.com/c"),
            Ev("On now", now - 600_000, now + 600_000, "https://teams.microsoft.com/b"),
            Ev("On now", now - 600_000, now + 600_000, "https://teams.microsoft.com/b", cal: "Work ICS"),
            Ev("Day", now, now + 86_400_000, "https://teams.microsoft.com/d", allDay: true),
            Ev("Fourth", now + 9_000_000, now + 9_600_000, "https://teams.microsoft.com/e"),
            Ev("Fifth", now + 9_600_000, now + 9_900_000, "https://teams.microsoft.com/f"),
        ], now);
        Assert.Equal(["On now", "Later", "Fourth"], list.Select(m => m.Title));
        Assert.True(list[0].Now);
        Assert.False(list[1].Now);
    }

    [Fact]
    public void Automatic_pages_are_off_by_default_and_make_rules_only_for_existing_pages()
    {
        var c = new AgentConfig { Pages = [new PageConfig { Id = "games", Title = "Games" }, new PageConfig { Id = "music", Title = "Music" }] };
        Assert.False(c.AutoPages.Enabled);
        Assert.Empty(AutoPages.Rules(c));
        c.AutoPages = new AutoPagesConfig { Enabled = true, Games = "games", Meetings = "gone", Music = "music" };
        var rules = AutoPages.Rules(c);
        Assert.Equal([AutoPages.GameId, AutoPages.MusicId], rules.Select(r => r.Id));
        Assert.All(rules, r => Assert.Equal("goto", r.Then));
        Assert.Equal("playing", rules[0].Match);
        Assert.True(rules[0].Priority > rules[1].Priority);
        Assert.False(AutoPages.WantsMic(c));
        c.Pages.Add(new PageConfig { Id = "gone", Title = "Calls" });
        Assert.True(AutoPages.WantsMic(c));
        Assert.Equal(7, AutoPages.Rules(c).Single(r => r.Id == AutoPages.MeetingId).Priority);
    }

    [Fact]
    public void Computer_alerts_wait_for_a_sustained_reading_and_come_once_until_it_drops()
    {
        using var push = new PushStore(NullLogger<PushStore>.Instance, Path.Combine(_dir, "events.json"));
        using var system = new SystemMonitor(NullLogger<SystemMonitor>.Instance);
        var alerts = new PcAlerts(new ConfigStore(Path.Combine(_dir, "config.json")), system, push, NullLogger<PcAlerts>.Instance);
        var c = new PcAlertsConfig();
        Assert.True(c.Enabled);
        PcSnapshot Snap(double? cpu, double used = 100) =>
            new(10, cpu, "cpu", 4, 16, null, 0, 0, [new DiskInfo("C:", used, 1000)], 0);
        var t0 = DateTimeOffset.UtcNow;
        Assert.Empty(alerts.Check(c, Snap(95), 0, t0));
        Assert.Empty(alerts.Check(c, Snap(95), 10_000, t0.AddSeconds(10)));
        var sent = alerts.Check(c, Snap(95), 16_000, t0.AddSeconds(16));
        Assert.Equal("cpuTemp", Assert.Single(sent).Kind);
        Assert.Empty(alerts.Check(c, Snap(96), 30_000, t0.AddSeconds(30))); // once
        Assert.Empty(alerts.Check(c, Snap(84), 40_000, t0.AddSeconds(40))); // re-armed below 85
        Assert.Empty(alerts.Check(c, Snap(95), 50_000, t0.AddMinutes(20)));
        Assert.Single(alerts.Check(c, Snap(95), 70_000, t0.AddMinutes(20).AddSeconds(20)));
        // a nearly full disk at once
        var disk = Assert.Single(alerts.Check(c, Snap(40, used: 960), 80_000, t0.AddMinutes(30)));
        Assert.Equal(("disk", "C:"), (disk.Kind, disk.Name));
        Assert.Empty(alerts.Check(with_disabled(c), Snap(99, used: 990), 90_000, t0.AddHours(2)));
    }

    private static PcAlertsConfig with_disabled(PcAlertsConfig c) => new() { Enabled = false, CpuTemp = c.CpuTemp, GpuTemp = c.GpuTemp, DiskPercent = c.DiskPercent };

    [Fact]
    public void Tailscale_addresses_are_100_64_slash_10()
    {
        Assert.True(Lan.IsTailscaleAddress("100.101.102.103"));
        Assert.True(Lan.IsTailscaleAddress("100.64.0.1"));
        Assert.False(Lan.IsTailscaleAddress("100.128.0.1"));
        Assert.False(Lan.IsTailscaleAddress("192.168.1.5"));
        Assert.False(Lan.IsTailscaleAddress("nope"));
    }

    [Fact]
    public void Teams_paths_reach_the_phone()
    {
        Assert.True(Lan.AllowedOverLan(new Microsoft.AspNetCore.Http.PathString("/api/teams")));
        Assert.True(Lan.AllowedOverLan(new Microsoft.AspNetCore.Http.PathString("/api/teams/action")));
    }
}
