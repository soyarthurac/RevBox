using System.ComponentModel;
using System.Diagnostics;

namespace RevBox.Agent;

/// <summary>
/// Windows Firewall rules for the Wi-Fi port. Windows asks about the agent the first time it listens, and an answer for
/// "private networks" only leaves a block rule for public ones, so a phone could not connect on a network Windows
/// counts as public. <see cref="AllowAsync"/> replaces the agent's own rules with two allow rules for every network
/// type: the agent's program and its Wi-Fi port (the port rule keeps working whatever folder the agent runs from). The
/// port is still guarded by the pairing key and the pinned certificate.
/// </summary>
public static class WindowsFirewall
{
    internal const string ProgramRule = "RevBox agent";
    internal static string PortRule(int port) => $"RevBox Wi-Fi {port}";

    private static readonly object Gate = new();
    private static (int Port, bool Allowed, long At)? _cache;

    /// <summary>True when the port rule is there, false when not, null off Windows or when netsh can't be asked.</summary>
    public static bool? Allowed(int port)
    {
        if (!OperatingSystem.IsWindows()) return null;
        lock (Gate)
            if (_cache is { } c && c.Port == port && Environment.TickCount64 - c.At < 30_000) return c.Allowed;
        try
        {
            using var p = Process.Start(new ProcessStartInfo("netsh")
            {
                ArgumentList = { "advfirewall", "firewall", "show", "rule", $"name={PortRule(port)}", "dir=in" },
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            });
            if (p is null) return null;
            _ = p.StandardOutput.ReadToEndAsync();
            _ = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(5000)) { try { p.Kill(); } catch { } return null; }
            var allowed = p.ExitCode == 0; // netsh exits 1 when no rule has that name
            lock (Gate) _cache = (port, allowed, Environment.TickCount64);
            return allowed;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { return null; }
    }

    /// <summary>The one command line, run elevated, that puts the rules in place.</summary>
    internal static string Script(int port, string exe) =>
        $"netsh advfirewall firewall delete rule name=all dir=in program=\"{exe}\" >nul 2>&1 & " +
        $"netsh advfirewall firewall delete rule name=\"{PortRule(port)}\" >nul 2>&1 & " +
        $"netsh advfirewall firewall add rule name=\"{ProgramRule}\" dir=in action=allow program=\"{exe}\" enable=yes profile=any >nul && " +
        $"netsh advfirewall firewall add rule name=\"{PortRule(port)}\" dir=in action=allow protocol=TCP localport={port} enable=yes profile=any >nul";

    /// <summary>Asks Windows (one UAC prompt) to add the rules. "ok", "cancelled" or "failed".</summary>
    public static async Task<string> AllowAsync(int port, ILogger log)
    {
        if (!OperatingSystem.IsWindows() || Environment.ProcessPath is not { } exe) return "failed";
        try
        {
            using var p = Process.Start(new ProcessStartInfo("cmd.exe", "/d /c " + Script(port, exe))
            {
                UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden,
            });
            if (p is null) return "failed";
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            await p.WaitForExitAsync(timeout.Token);
            lock (Gate) _cache = null;
            var ok = p.ExitCode == 0 && Allowed(port) == true;
            log.LogInformation("firewall: Wi-Fi port {Port} {Result}", port, ok ? "allowed on every network" : "rules not added");
            return ok ? "ok" : "failed";
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { return "cancelled"; } // the UAC prompt was declined
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or OperationCanceledException)
        {
            log.LogWarning("firewall: could not add the rules: {Msg}", ex.Message);
            return "failed";
        }
    }
}
