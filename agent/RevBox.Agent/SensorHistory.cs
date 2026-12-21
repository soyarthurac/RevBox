namespace RevBox.Agent;

/// <summary>
/// The Sensor chart widget's memory: the computer's readings every 10 seconds over the last 24 hours (CPU load and
/// temperature, GPU load, temperature and fan, memory, network down and up). Kept in memory only; a restart starts over.
/// </summary>
public sealed class SensorHistory(SystemMonitor monitor) : BackgroundService
{
    public const int StepSec = 10, Points = 24 * 3600 / StepSec;
    public static readonly string[] Sensors = ["cpu", "cpuTemp", "gpu", "gpuTemp", "gpuFan", "mem", "netDown", "netUp"];
    private readonly Dictionary<string, float[]> _rings = Sensors.ToDictionary(s => s, _ => Enumerable.Repeat(float.NaN, Points).ToArray());
    private readonly Lock _gate = new();
    private long _count;   // samples taken so far; the newest sits at (_count - 1) % Points

    internal static double? Value(PcSnapshot p, string sensor) => sensor switch
    {
        "cpu" => p.Cpu,
        "cpuTemp" => p.CpuTemp,
        "gpu" => p.Gpu?.Util,
        "gpuTemp" => p.Gpu?.Temp,
        "gpuFan" => p.Gpu?.Fan,
        "mem" => p.RamTotalGb > 0 ? p.RamUsedGb / p.RamTotalGb * 100 : null,
        "netDown" => p.NetDownBps / 1024,
        "netUp" => p.NetUpBps / 1024,
        _ => null,
    };

    internal void Add(PcSnapshot? p)
    {
        lock (_gate)
        {
            var at = (int)(_count % Points);
            foreach (var s in Sensors) _rings[s][at] = p is not null && Value(p, s) is { } v && double.IsFinite(v) ? (float)v : float.NaN;
            _count++;
        }
    }

    /// <summary>The last <paramref name="minutes"/> of one sensor, oldest first, averaged down to at most 240 points (null where
    /// nothing was read).</summary>
    public object? Range(string? sensor, int minutes)
    {
        if (sensor is null || !_rings.TryGetValue(sensor, out var ring)) return null;
        minutes = Math.Clamp(minutes, 5, 24 * 60);
        lock (_gate)
        {
            var have = (int)Math.Min(_count, Points);
            var want = Math.Min(have, minutes * 60 / StepSec);
            var start = _count - want;
            var buckets = Math.Min(240, Math.Max(1, want));
            var per = Math.Max(1.0, want / (double)buckets);
            var values = new double?[want == 0 ? 0 : buckets];
            for (var b = 0; b < values.Length; b++)
            {
                double sum = 0; var n = 0;
                for (var i = (int)(b * per); i < Math.Min(want, (int)((b + 1) * per)); i++)
                {
                    var v = ring[(int)((start + i) % Points)];
                    if (!float.IsNaN(v)) { sum += v; n++; }
                }
                values[b] = n > 0 ? Math.Round(sum / n, 1) : null;
            }
            return new { sensor, minutes, step = per * StepSec, values };
        }
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(StepSec), ct); } catch (OperationCanceledException) { return; }
            Add(monitor.Snapshot());
        }
    }
}
