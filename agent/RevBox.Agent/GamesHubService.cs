namespace RevBox.Agent;

/// <summary>Settings › Connections › Games Hub.</summary>
public sealed class GamesHubConfig
{
    /// <summary>Windows: count the FPS and play time of the game in front for the Games widget (on by default).</summary>
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Runs the Games Hub (GamesHub.cs) inside the agent on Windows while it is turned on: a thread that looks at the game
/// in front every second and pushes it to this agent's own /api/push. Turning it off or on applies within seconds. When
/// the separate PhoneBox Games Tab collector already runs for this Windows user, the hub stays out of its way.
/// </summary>
public sealed class GamesHubService(ConfigStore config, AgentEndpoint endpoint, ILogger<GamesHubService> log) : BackgroundService
{
    /// <summary>Null while FPS can be counted; otherwise why not (Settings shows the permission button).</summary>
    public static volatile string? FpsProblem;
    public static volatile bool Running;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!OperatingSystem.IsWindows()) return;
#if WINDOWS
        try { await Task.Delay(TimeSpan.FromSeconds(5), ct).ConfigureAwait(false); } catch (OperationCanceledException) { return; }
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (!config.Get().GamesHub.Enabled) { await Task.Delay(TimeSpan.FromSeconds(5), ct).ConfigureAwait(false); continue; }
                await RunOnceAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                log.LogWarning("games hub: {Msg}", ex.Message);
                try { await Task.Delay(TimeSpan.FromMinutes(1), ct).ConfigureAwait(false); } catch (OperationCanceledException) { break; }
            }
        }
#else
        await Task.CompletedTask;
#endif
    }

#if WINDOWS
    private async Task RunOnceAsync(CancellationToken ct)
    {
        using var mutex = new Mutex(true, @"Local\PhoneBoxGamesTab", out var first);
        if (!first)
        {
            log.LogInformation("games hub: the PhoneBox Games Tab collector already runs; the hub waits");
            await Task.Delay(TimeSpan.FromMinutes(1), ct).ConfigureAwait(false);
            return;
        }
        try
        {
            GamesHub.Hub.StopSource = new CancellationTokenSource();
            GamesHub.Hub.OpenLog();
            var error = GamesHub.Etw.Start();
            FpsProblem = error;
            if (error != null)
                log.LogInformation("games hub: FPS unavailable ({Error}); Settings › Connections › Games Hub can add this user to Performance Log Users", error);
            var tracker = new GamesHub.Tracker(endpoint.Port);
            var thread = new Thread(() => { try { tracker.Run(error); } catch (Exception ex) { GamesHub.Hub.Log("stopped: " + ex); } })
            { IsBackground = true, Name = "games hub" };
            Running = true;
            thread.Start();
            log.LogInformation("games hub: started");
            // until the agent stops or the switch goes off
            while (!ct.IsCancellationRequested && config.Get().GamesHub.Enabled && thread.IsAlive)
                try { await Task.Delay(TimeSpan.FromSeconds(2), ct).ConfigureAwait(false); } catch (OperationCanceledException) { }
            GamesHub.Hub.StopSource.Cancel();
            thread.Join(TimeSpan.FromSeconds(3));
            try { tracker.Stop(); } catch { }
            GamesHub.Etw.Stop();
            log.LogInformation("games hub: stopped");
        }
        finally
        {
            Running = false;
            mutex.ReleaseMutex();
        }
    }
#endif

    /// <summary>Asks Windows (one UAC prompt) to add this user to Performance Log Users, which FPS needs. "ok", "cancelled" or "failed".</summary>
    public static async Task<string> AllowFpsAsync(ILogger log)
    {
        if (!OperatingSystem.IsWindows()) return "failed";
        var user = (Environment.UserDomainName + "\\" + Environment.UserName).Replace("'", "''");
        try
        {
            // S-1-5-32-559 is Performance Log Users in every Windows language
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe",
                $"-NoProfile -NonInteractive -WindowStyle Hidden -Command \"Add-LocalGroupMember -SID S-1-5-32-559 -Member '{user}' -ErrorAction SilentlyContinue; exit 0\"")
            { UseShellExecute = true, Verb = "runas", WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden });
            if (p is null) return "failed";
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            await p.WaitForExitAsync(timeout.Token);
            log.LogInformation("games hub: Performance Log Users {Result}", p.ExitCode == 0 ? "joined (sign out and back in for FPS)" : "not changed");
            return p.ExitCode == 0 ? "ok" : "failed";
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223) { return "cancelled"; }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or OperationCanceledException)
        {
            log.LogWarning("games hub: could not change the group: {Msg}", ex.Message);
            return "failed";
        }
    }
}
