using System.Text.Json;

namespace RevBox.Agent;

/// <summary>Alerts on the phone for the computer's health (Settings › Rules › Computer alerts, on by default).</summary>
public sealed class PcAlertsConfig
{
    public bool Enabled { get; set; } = true;
    /// <summary>The CPU at or above this temperature (°C) for 15 seconds.</summary>
    public double CpuTemp { get; set; } = 90;
    /// <summary>The GPU at or above this temperature (°C) for 15 seconds.</summary>
    public double GpuTemp { get; set; } = 85;
    /// <summary>A disk at or above this share full (%).</summary>
    public double DiskPercent { get; set; } = 95;

    internal static PcAlertsConfig Normalized(PcAlertsConfig? c)
    {
        c ??= new();
        c.CpuTemp = Math.Clamp(double.IsFinite(c.CpuTemp) ? c.CpuTemp : 90, 50, 110);
        c.GpuTemp = Math.Clamp(double.IsFinite(c.GpuTemp) ? c.GpuTemp : 85, 50, 110);
        c.DiskPercent = Math.Clamp(double.IsFinite(c.DiskPercent) ? c.DiskPercent : 95, 50, 100);
        return c;
    }
}

/// <summary>
/// Watches the computer's readings (<see cref="SystemMonitor"/>) and sends the phone a warning notification, which wakes
/// it and makes it vibrate, when the CPU or the GPU stays hot for <see cref="SustainSec"/> seconds or a disk is nearly full.
/// Each alert comes once, then again only after the reading has gone back below its limit (5 °C or 2 % under it) and at
/// most every <see cref="Cooldown"/>. The phone words it in its own language from the alert's kind ("cpuTemp", "gpuTemp",
/// "disk") and value; the title and text sent with it are the English fallback.
/// </summary>
public sealed class PcAlerts(ConfigStore config, SystemMonitor system, PushStore push, ILogger<PcAlerts> log) : BackgroundService
{
    internal const int SustainSec = 15;
    internal static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(15);

    private sealed class Watch
    {
        public long? Since;
        public bool Armed = true;
        public DateTimeOffset Last = DateTimeOffset.MinValue;
    }

    private readonly Dictionary<string, Watch> _watches = new(StringComparer.Ordinal);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try { await Task.Delay(TimeSpan.FromSeconds(20), ct); } catch (OperationCanceledException) { return; } // first readings
        while (!ct.IsCancellationRequested)
        {
            try { Check(config.Get().PcAlerts, system.Snapshot(), Environment.TickCount64, DateTimeOffset.UtcNow); }
            catch (Exception ex) { log.LogDebug("alerts: {Msg}", ex.Message); }
            try { await Task.Delay(TimeSpan.FromSeconds(5), ct); } catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>One look at the readings; returns the alerts sent (for tests).</summary>
    internal List<(string Kind, string Name, double Value)> Check(PcAlertsConfig c, PcSnapshot? s, long tickMs, DateTimeOffset now)
    {
        var sent = new List<(string, string, double)>();
        if (!c.Enabled || s is null) { _watches.Clear(); return sent; }
        void Look(string key, string kind, string name, double? value, double limit, double margin, int sustainSec)
        {
            if (!_watches.TryGetValue(key, out var w)) _watches[key] = w = new Watch();
            if (value is not { } v || !double.IsFinite(v)) { w.Since = null; return; }
            if (v < limit - margin) { w.Armed = true; w.Since = null; return; }
            if (v < limit) { w.Since = null; return; }
            w.Since ??= tickMs;
            if (!w.Armed || tickMs - w.Since < sustainSec * 1000L || now - w.Last < Cooldown) return;
            w.Armed = false;
            w.Last = now;
            sent.Add((kind, name, v));
            Send(kind, name, v);
        }
        Look("cpu", "cpuTemp", "CPU", s.CpuTemp, c.CpuTemp, 5, SustainSec);
        Look("gpu", "gpuTemp", s.Gpu?.Name ?? "GPU", s.Gpu?.Temp, c.GpuTemp, 5, SustainSec);
        foreach (var d in s.Disks)
            if (d.TotalGb > 1)
                Look("disk:" + d.Name, "disk", d.Name, Math.Round(d.UsedGb / d.TotalGb * 100, 1), c.DiskPercent, 2, 0);
        return sent;
    }

    private void Send(string kind, string name, double value)
    {
        var (title, text) = kind switch
        {
            "cpuTemp" => ("The CPU is hot", $"CPU at {value:0} °C"),
            "gpuTemp" => ("The GPU is hot", $"{name} at {value:0} °C"),
            _ => ("A disk is nearly full", $"{name} is {value:0}% full"),
        };
        push.Emit("notify", JsonSerializer.SerializeToElement(new { title, text, level = "warn", wake = true, alert = kind, name, value = Math.Round(value) }));
        log.LogInformation("alerts: {Text}", text);
    }
}
