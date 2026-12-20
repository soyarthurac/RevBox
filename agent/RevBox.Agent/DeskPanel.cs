using System.Diagnostics;

namespace RevBox.Agent;

/// <summary>
/// The panel on this computer (1.0.2): the phone's panel (/panel/ on the local port) in a small browser app window next
/// to the mouse, opened from the tray or with a hotkey (Settings › General › Panel on this computer). Edge, Chrome or
/// Brave in app mode, so it has no tabs or address bar; pressing the hotkey again closes it.
/// </summary>
public static class DeskPanel
{
    private static readonly Dictionary<string, uint> Mods = new(StringComparer.Ordinal)
    {
        ["ctrl"] = 0x2, ["control"] = 0x2, ["alt"] = 0x1, ["shift"] = 0x4, ["win"] = 0x8,
    };

    /// <summary>"ctrl+alt+space" → (modifiers for RegisterHotKey, virtual key), or null when it isn't a usable hotkey:
    /// at least one modifier and exactly one key (a letter, a digit, F1–F24, space).</summary>
    public static (uint Mods, uint Key)? ParseHotkey(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        uint mods = 0, key = 0;
        foreach (var raw in text.ToLowerInvariant().Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Mods.TryGetValue(raw, out var m)) { mods |= m; continue; }
            if (key != 0) return null;
            if (raw.Length == 1 && raw[0] is >= 'a' and <= 'z') key = (uint)char.ToUpperInvariant(raw[0]);
            else if (raw.Length == 1 && raw[0] is >= '0' and <= '9') key = raw[0];
            else if (raw == "space") key = 0x20;
            else if (raw.Length is 2 or 3 && raw[0] == 'f' && int.TryParse(raw[1..], out var f) && f is >= 1 and <= 24) key = (uint)(0x70 + f - 1);
            else return null;
        }
        return mods != 0 && key != 0 ? (mods, key) : null;
    }

    /// <summary>The window's top-left corner: next to the mouse, kept inside the screen's work area.</summary>
    public static (int X, int Y) Place(int mouseX, int mouseY, int width, int height, int areaLeft, int areaTop, int areaRight, int areaBottom)
    {
        var x = mouseX - width / 2;
        var y = mouseY + 16;
        if (y + height > areaBottom) y = mouseY - height - 16;
        x = Math.Clamp(x, areaLeft, Math.Max(areaLeft, areaRight - width));
        y = Math.Clamp(y, areaTop, Math.Max(areaTop, areaBottom - height));
        return (x, y);
    }

    private static Process? _open;

    /// <summary>Opens the window at (x, y), or closes it when it is open.</summary>
    public static void Toggle(string baseUrl, DeskPanelConfig cfg, int x, int y)
    {
        try
        {
            if (_open is { HasExited: false } p) { p.Kill(entireProcessTree: true); _open = null; return; }
        }
        catch { _open = null; }
        var url = baseUrl.TrimEnd('/') + "/panel/?desk=1";
        var args = $"--app={url} --window-size={cfg.Width},{cfg.Height} --window-position={x},{y} --user-data-dir=\"{Path.Combine(AppPaths.ConfigDir, "deskpanel")}\"";
        foreach (var exe in new[] { "msedge", "chrome", "brave" })
        {
            try
            {
                _open = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true });
                if (_open is not null) return;
            }
            catch { }
        }
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
}
