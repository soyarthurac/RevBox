using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RevBox.Agent;

/// <summary>
/// Logos of well-known apps and sites (VS Code, Chrome, Firefox, Spotify, YouTube, Discord, Steam…) for shortcuts
/// whose program has no icon of its own to read: a URL, a protocol handler (spotify:), a shell address
/// (shell:AppsFolder\…), "open -a Spotify" on macOS, or a program that is not installed on this computer. The logos
/// come from brand-icons.json (tools/brand-icons, built from Simple Icons and Devicon, see THIRD-PARTY-NOTICES.txt)
/// and are served as an SVG tile: the brand's own color with the logo in white (black on a light brand color).
/// </summary>
internal static class BrandIcons
{
    internal sealed record Brand(string Id, string Title, string Hex, string ViewBox, string Svg, string[] Exe, Regex? Match, string[] Labels);

    private static readonly Lazy<Brand[]> All = new(() => Load(AppPaths.Resource("brand-icons.json")));

    internal static IReadOnlyList<Brand> Brands => All.Value;

    internal static Brand[] Load(Stream? stream)
    {
        if (stream is null) return [];
        using (stream)
        using (var doc = JsonDocument.Parse(stream))
        {
            var list = new List<Brand>();
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                static string[] Strings(JsonElement e, string name) =>
                    e.TryGetProperty(name, out var a) ? a.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToArray() : [];
                var match = Strings(e, "match");
                list.Add(new Brand(
                    e.GetProperty("id").GetString()!, e.GetProperty("title").GetString()!, e.GetProperty("hex").GetString()!,
                    e.GetProperty("viewBox").GetString()!, e.GetProperty("svg").GetString()!,
                    Strings(e, "exe"),
                    // A pattern only counts on its own: "firefox" must not match inside "notfirefoxish".
                    match.Length == 0 ? null : new Regex(@"(?<![a-z0-9])(?:" + string.Join("|", match) + @")(?![a-z0-9])",
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200)),
                    Strings(e, "labels")));
            }
            return list.ToArray();
        }
    }

    /// <summary>The brand a shortcut opens, or null. builtin: commands never get one.</summary>
    public static Brand? For(Shortcut sc) => Find(sc.Cmd, sc.Args, sc.Label, Brands);

    internal static Brand? Find(string? cmd, string? args, string? label, IReadOnlyList<Brand> brands)
    {
        cmd = (cmd ?? "").Trim();
        if (cmd.StartsWith("builtin:", StringComparison.OrdinalIgnoreCase)) return null;
        var exe = ExeName(cmd);
        var text = (cmd + " " + (args ?? "")).Trim();
        var name = (label ?? "").Trim();
        foreach (var b in brands)
        {
            if (exe.Length > 0 && b.Exe.Contains(exe, StringComparer.OrdinalIgnoreCase)) return b;
            try { if (b.Match is { } m && text.Length > 0 && m.IsMatch(text)) return b; }
            catch (RegexMatchTimeoutException) { }
        }
        // Last, the key's own name ("Spotify", "VS Code"), for a shortcut whose command says nothing about the app.
        if (name.Length > 0)
            foreach (var b in brands)
                if (b.Labels.Contains(name, StringComparer.OrdinalIgnoreCase)) return b;
        return null;
    }

    /// <summary>"C:\…\Code.exe" → "code"; "/usr/bin/firefox" → "firefox"; "Spotify.app" → "spotify"; "" for a URL or address.</summary>
    internal static string ExeName(string cmd)
    {
        cmd = cmd.Trim().Trim('"');
        if (cmd.Length == 0 || !ShortcutIcons.LooksLikeFilePath(cmd)) return "";
        var file = cmd.Replace('\\', '/');
        file = file.TrimEnd('/');
        file = file[(file.LastIndexOf('/') + 1)..];
        foreach (var ext in new[] { ".exe", ".cmd", ".bat", ".lnk", ".app", ".desktop", ".appimage", ".sh" })
            if (file.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) { file = file[..^ext.Length]; break; }
        return file.ToLowerInvariant();
    }

    /// <summary>The logo as a square SVG tile.</summary>
    public static byte[] Svg(Brand b)
    {
        var hex = Regex.IsMatch(b.Hex, "^[0-9A-Fa-f]{6}$") ? b.Hex : "6B7280";
        var fg = Luminance(hex) > 0.6 ? "#000" : "#fff";
        var svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\"><title>{System.Security.SecurityElement.Escape(b.Title)}</title>" +
                  $"<rect width=\"100\" height=\"100\" rx=\"22\" fill=\"#{hex}\"/>" +
                  $"<svg x=\"20\" y=\"20\" width=\"60\" height=\"60\" viewBox=\"{b.ViewBox}\" fill=\"{fg}\">{b.Svg}</svg></svg>";
        return Encoding.UTF8.GetBytes(svg);
    }

    /// <summary>Relative luminance (0 black … 1 white) of an RRGGBB color.</summary>
    internal static double Luminance(string hex)
    {
        static double C(string h, int i)
        {
            var v = Convert.ToInt32(h.Substring(i, 2), 16) / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * C(hex, 0) + 0.7152 * C(hex, 2) + 0.0722 * C(hex, 4);
    }
}
