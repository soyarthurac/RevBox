using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RevBox.Agent;

/// <summary>What the App in front widget shows: the app's name, CPU and memory (all its processes, from the process
/// list) and how much it reads and writes per second (files and network together, Windows' I/O counters).</summary>
public sealed record FrontAppView(bool Supported, string? Name, string? Title, int Count, double Cpu, double MemMb, double? IoKbps, bool HasIcon);

/// <summary>
/// The App in front widget (1.0.1): follows the window in front on Windows. Windows keeps no per-app network figure that a
/// normal program can read, so the widget shows the app's input / output (disk and network) instead, and says so.
/// </summary>
public sealed class FrontAppStats(ProcessMonitor procs)
{
    private readonly object _gate = new();
    private string? _lastName;
    private ulong _lastBytes;
    private long _lastTs;

    public FrontAppView Current()
    {
#if WINDOWS
        if (FrontWindow.CurrentApp() is not { } front) return new(true, null, null, 0, 0, 0, null, false);
        var group = procs.Snapshot().FirstOrDefault(g => g.Name.Equals(front.Process, StringComparison.OrdinalIgnoreCase));
        return new(true, front.Process, group?.Title ?? front.Process, group?.Count ?? 1, group?.Cpu ?? 0, group?.MemMb ?? 0,
            IoRate(front.Process), group?.HasIcon ?? false);
#else
        _ = procs;
        return new(false, null, null, 0, 0, 0, null, false);
#endif
    }

    /// <summary>Kilobytes per second since the last call for the same app; null on the first call for an app.</summary>
    internal double? Rate(string name, ulong bytes, long ts)
    {
        lock (_gate)
        {
            double? rate = null;
            var seconds = (ts - _lastTs) / (double)Stopwatch.Frequency;
            if (name == _lastName && seconds > 0.2 && bytes >= _lastBytes) rate = Math.Round((bytes - _lastBytes) / 1024.0 / seconds, 1);
            (_lastName, _lastBytes, _lastTs) = (name, bytes, ts);
            return rate;
        }
    }

#if WINDOWS
    private double? IoRate(string name)
    {
        ulong total = 0;
        foreach (var p in Process.GetProcessesByName(name))
        {
            using (p)
            {
                try
                {
                    if (GetProcessIoCounters(p.Handle, out var io)) total += io.ReadTransferCount + io.WriteTransferCount + io.OtherTransferCount;
                }
                catch { /* a process of another user or a protected one: its counters are not readable */ }
            }
        }
        return Rate(name, total, Stopwatch.GetTimestamp());
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
    }

    [DllImport("kernel32.dll")] private static extern bool GetProcessIoCounters(nint process, out IoCounters counters);
#endif
}
