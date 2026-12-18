using System.Diagnostics;

namespace RevBox.Agent;

/// <summary>
/// Ends the agent when it does not stop by itself. A service or thread that never returns kept the process alive after
/// Quit or a self-update: the tray icon was gone, yet the old copy still held the single-instance lock, so starting
/// RevBox again only opened the settings page until the process was ended in Task Manager.
/// </summary>
public static class ShutdownWatchdog
{
    /// <summary>How long a normal stop may take; the host's own shutdown timeout is 30 seconds.</summary>
    internal static TimeSpan Limit { get; set; } = TimeSpan.FromSeconds(45);

    private static int _armed;
    private static volatile bool _restartHandedOver;

    /// <summary>Starts the countdown once, when the host begins stopping.</summary>
    public static void Arm(ILogger log, string[] args)
    {
        if (Interlocked.Exchange(ref _armed, 1) == 1) return;
        log.LogInformation("stopping{Restart}", AppRestart.Requested ? " (restart)" : "");
        new Thread(() =>
        {
            Thread.Sleep(Limit);
            try
            {
                log.LogWarning("the agent did not stop within {Seconds} s; ending it now", (int)Limit.TotalSeconds);
                if (AppRestart.Requested && !_restartHandedOver
                    && !AppRestart.ServiceManaged(Environment.GetEnvironmentVariable, Environment.ProcessId, AppRestart.ParentName)
                    && (AppRestart.Executable ?? Environment.ProcessPath) is { } exe)
                {
                    _restartHandedOver = true;
                    Process.Start(AppRestart.StartInfo(exe, args)); // it waits for the lock this process leaves behind
                }
            }
            catch { }
            Process.GetCurrentProcess().Kill(); // the lock is released as abandoned, which the next start accepts
        }) { IsBackground = true, Name = "shutdown watchdog" }.Start();
    }

    /// <summary>The normal path started the new instance itself: the watchdog must not start a second one.</summary>
    public static void RestartHandedOver() => _restartHandedOver = true;
}
