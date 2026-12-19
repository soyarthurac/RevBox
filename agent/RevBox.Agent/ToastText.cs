using System.Xml.Linq;

namespace RevBox.Agent;

/// <summary>Reading a Windows toast: its title and text, and a readable name for the app that sent it.</summary>
internal static class ToastText
{
    private static readonly (string Needle, string Name)[] Known =
    [
        ("msteams", "Teams"), ("teams", "Teams"), ("outlook", "Outlook"), ("whatsapp", "WhatsApp"), ("telegram", "Telegram"),
        ("discord", "Discord"), ("slack", "Slack"), ("spotify", "Spotify"), ("msedge", "Edge"), ("chrome", "Chrome"),
        ("firefox", "Firefox"), ("308046b0af4a39cb", "Firefox"), ("windows.defender", "Windows Security"),
    ];

    /// <summary>The first text of a toast's generic binding as its title, the rest as its body.</summary>
    internal static (string Title, string Text) Parse(string xml)
    {
        try
        {
            var doc = XDocument.Parse(xml);
            var binding = doc.Descendants("binding").FirstOrDefault(b => (string?)b.Attribute("template") is "ToastGeneric" or null) ?? doc.Descendants("binding").FirstOrDefault();
            var texts = (binding ?? doc.Root!).Descendants("text").Select(t => t.Value.Trim()).Where(t => t.Length > 0).ToList();
            return (texts.FirstOrDefault() ?? "", string.Join("\n", texts.Skip(1)));
        }
        catch { return ("", ""); }
    }

    /// <summary>A readable name for an app id: "MSTeams_8wekyb3d8bbwe!MSTeams" is MSTeams, "Microsoft.Office.OUTLOOK.EXE.15" is OUTLOOK.</summary>
    internal static string FriendlyApp(string appId)
    {
        if (string.IsNullOrWhiteSpace(appId)) return "";
        var l = appId.ToLowerInvariant();
        foreach (var (needle, name) in Known) if (l.Contains(needle)) return name;
        var id = appId;
        var bang = id.IndexOf('!');
        if (bang > 0) id = id[(bang + 1)..];
        var slash = id.LastIndexOfAny(['\\', '/']);
        if (slash >= 0) id = id[(slash + 1)..];
        if (id.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return id[..^4];
        var parts = id.Split('.', StringSplitOptions.RemoveEmptyEntries);
        var exe = Array.FindIndex(parts, p => p.Equals("exe", StringComparison.OrdinalIgnoreCase));
        if (exe > 0) return parts[exe - 1];
        return parts.Length > 0 ? parts[^1].Split('_')[0] : id;
    }

}
