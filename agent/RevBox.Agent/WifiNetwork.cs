using System.Diagnostics;

namespace RevBox.Agent;

/// <summary>
/// The Wi-Fi network this computer is connected to, for the "on the Wi-Fi network" rule (places: home, office…). Read
/// with the system's own tool every 15 seconds at most, in the background so a rule never waits: Windows
/// <c>netsh wlan show interfaces</c>, Linux <c>nmcli</c> (or <c>iwgetid</c>), macOS <c>ipconfig getsummary</c>. Only the
/// network's name is kept, in memory; it is never sent anywhere.
/// </summary>
public static class WifiNetwork
{
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(15);
    private static string? _name;
    private static long _readAt = long.MinValue / 2;
    private static int _reading;

    /// <summary>Tests decide the network.</summary>
    internal static Func<string?>? Fake;

    /// <summary>The network's name now (the last reading), or null when not on Wi-Fi or not known yet.</summary>
    public static string? Current()
    {
        if (Fake is not null) return Fake();
        if (Environment.TickCount64 - Interlocked.Read(ref _readAt) >= Every.TotalMilliseconds && Interlocked.Exchange(ref _reading, 1) == 0)
        {
            _ = Task.Run(() =>
            {
                try { _name = Read(); }
                catch { _name = null; }
                finally { Interlocked.Exchange(ref _readAt, Environment.TickCount64); Interlocked.Exchange(ref _reading, 0); }
            });
        }
        return _name;
    }

    private static string? Read()
    {
        if (OperatingSystem.IsWindows()) return FromNetsh(Run("netsh", "wlan show interfaces"));
        if (OperatingSystem.IsMacOS()) return FromSummary(Run("ipconfig", "getsummary en0"));
        return FromNmcli(Run("nmcli", "-t -f active,ssid dev wifi")) ?? Clean(Run("iwgetid", "-r"));
    }

    /// <summary>netsh's "SSID : name" line (not BSSID); the label is the same in every Windows language.</summary>
    internal static string? FromNetsh(string? output) => Field(output, "SSID");

    /// <summary>macOS: "SSID : name" in the interface summary.</summary>
    internal static string? FromSummary(string? output) => Field(output, "SSID");

    /// <summary>nmcli -t: "yes:name" for the network in use (a colon in the name is written as \:).</summary>
    internal static string? FromNmcli(string? output) =>
        output?.Split('\n').Select(l => l.TrimEnd('\r')).FirstOrDefault(l => l.StartsWith("yes:", StringComparison.Ordinal)) is { } line
            ? Clean(line[4..].Replace("\\:", ":")) : null;

    private static string? Field(string? output, string label)
    {
        if (output is null) return null;
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.Trim();
            var colon = line.IndexOf(':');
            if (colon <= 0 || !line[..colon].Trim().Equals(label, StringComparison.OrdinalIgnoreCase)) continue;
            return Clean(line[(colon + 1)..]);
        }
        return null;
    }

    private static string? Clean(string? name) => string.IsNullOrWhiteSpace(name) || name.Trim().Length > 64 ? null : name.Trim();

    private static string? Run(string tool, string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(tool, args)
            {
                RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true,
            });
            if (p is null) return null;
            var output = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(3000)) { try { p.Kill(); } catch { } return null; }
            return output.Result;
        }
        catch { return null; } // the tool is not installed
    }
}
