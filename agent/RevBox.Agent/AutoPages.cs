namespace RevBox.Agent;

/// <summary>
/// Automatic pages (Settings › Rules › Automatic pages, off by default): the phone turns to a page while a game is played
/// (Games Hub's "playing"), while Teams or Zoom uses the microphone (a call) or while Spotify plays, and back when it ends.
/// They are ordinary page-switch rules made from these settings (<see cref="Rules"/>), so they follow the rules' priorities:
/// a call wins over a game, a game over music, and a page of the user's own rules with a higher priority wins over them.
/// </summary>
public sealed class AutoPagesConfig
{
    public bool Enabled { get; set; }
    /// <summary>The page shown while a game is played (a page id; empty = none).</summary>
    public string? Games { get; set; }
    /// <summary>The page shown during a Teams or Zoom call.</summary>
    public string? Meetings { get; set; }
    /// <summary>The page shown while Spotify plays.</summary>
    public string? Music { get; set; }

    internal static AutoPagesConfig Normalized(AutoPagesConfig? c)
    {
        c ??= new();
        static string? Id(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        c.Games = Id(c.Games);
        c.Meetings = Id(c.Meetings);
        c.Music = Id(c.Music);
        return c;
    }
}

public static class AutoPages
{
    internal const string GameId = "auto-page-games", MeetingId = "auto-page-meetings", MusicId = "auto-page-music";

    /// <summary>The page-switch rules the settings make; none while automatic pages are off or a page is missing.</summary>
    internal static List<RuleConfig> Rules(AgentConfig c)
    {
        var a = c.AutoPages;
        if (a is null || !a.Enabled) return [];
        var pages = c.Pages.Where(p => p.Enabled).Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var rules = new List<RuleConfig>();
        void Add(string id, string name, string? page, string when, string? match, int priority, int holdSec)
        {
            if (page is null || !pages.Contains(page)) return;
            rules.Add(new RuleConfig { Id = id, Name = name, Enabled = true, When = when, Match = match, Then = "goto", Page = page, Priority = priority, HoldSec = holdSec });
        }
        // Games Hub sets "playing" (for 15 s, renewed every second) while a game is in front
        Add(GameId, "Game", a.Games, "push", "playing", 6, 10);
        Add(MeetingId, "Call", a.Meetings, "mic-in-use", "teams|zoom", 7, 10);
        Add(MusicId, "Music", a.Music, "media-playing", "spotify", 4, 15);
        return rules;
    }

    /// <summary>An automatic call page reads the microphone.</summary>
    internal static bool WantsMic(AgentConfig c) => Rules(c).Any(r => r.When == "mic-in-use");
}
