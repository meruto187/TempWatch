using LibreHardwareMonitor.Hardware;
using TempWatch.Core;

namespace TempWatch.Sensors;

public sealed class SensorService : IDisposable
{
    private readonly Computer? _computer;
    private readonly bool _demo;
    private readonly int _intervalMs;
    private readonly Dictionary<string, SensorInfo> _infoCache = new();
    private readonly DateTime _started = DateTime.Now;
    private Thread? _thread;
    private volatile bool _stop;

    public bool IsDemo => _demo;
    public event Action<SensorSnapshot>? Updated;

    public SensorService(bool demo, int pollSeconds)
    {
        _demo = demo;
        _intervalMs = Math.Clamp(pollSeconds, 1, 10) * 1000;

        if (!demo)
        {
            try
            {
                _computer = new Computer
                {
                    IsCpuEnabled = true,
                    IsGpuEnabled = true,
                    IsMotherboardEnabled = true,
                    IsControllerEnabled = true,
                    IsStorageEnabled = false,
                    IsMemoryEnabled = false,
                    IsNetworkEnabled = false,
                    IsPsuEnabled = false,
                    IsBatteryEnabled = false
                };
            }
            catch
            {
                _computer = null;
            }
        }
    }

    public void Start()
    {
        if (_thread != null)
            return;
        _thread = new Thread(Loop) { IsBackground = true, Name = "TempWatch sensors" };
        _thread.Start();
    }

    private void Loop()
    {
        string? openError = null;
        if (_computer != null)
        {
            try { _computer.Open(); }
            catch (Exception ex) { openError = ex.Message; }
        }

        while (!_stop)
        {
            SensorSnapshot snapshot;
            try
            {
                snapshot = _demo ? ReadDemo() : ReadHardware(openError);
            }
            catch (Exception ex)
            {
                snapshot = new SensorSnapshot
                {
                    Elevated = Elevation.IsElevated,
                    Error = ex.Message
                };
            }

            try { Updated?.Invoke(snapshot); } catch { }

            for (int slept = 0; slept < _intervalMs && !_stop; slept += 100)
                Thread.Sleep(100);
        }

        try { _computer?.Close(); } catch { }
    }

    private SensorSnapshot ReadHardware(string? openError)
    {
        if (_computer == null)
        {
            return new SensorSnapshot
            {
                Elevated = Elevation.IsElevated,
                Limited = true,
                Error = openError
            };
        }

        _computer.Accept(new SensorVisitor(_ => { }));

        var values = new List<SensorValue>();
        bool sawCpu = false;

        var hardware = Flatten(_computer.Hardware).ToList();
        foreach (var hw in hardware)
        {
            try { hw.Update(); } catch { }
        }

        foreach (var hw in hardware)
        {
            var kind = KindFor(hw.HardwareType);
            if (kind is SensorKind.Cpu or SensorKind.Dgpu or SensorKind.Igpu or SensorKind.Gpu)
            {
                var sensor = PickTemperature(hw, kind);
                if (sensor?.Value is float v && v > 0)
                {
                    if (kind == SensorKind.Cpu) sawCpu = true;
                    values.Add(new SensorValue(InfoFor(hw, sensor, kind), v));
                }
            }

            foreach (var fan in hw.Sensors.Where(s => s.SensorType == SensorType.Fan && s.Value is > 0))
            {
                if (values.Any(x => x.Info.Type == SensorType.Fan))
                    break;
                values.Add(new SensorValue(InfoFor(hw, fan, SensorKind.Fan), fan.Value));
            }
        }

        bool elevated = Elevation.IsElevated;
        return new SensorSnapshot
        {
            Values = values,
            Elevated = elevated,
            Limited = !elevated && !sawCpu,
            Error = openError
        };
    }

    private SensorInfo InfoFor(IHardware hw, ISensor sensor, SensorKind kind)
    {
        string key = hw.Identifier + "|" + sensor.Identifier;
        if (_infoCache.TryGetValue(key, out var existing))
            return existing;

        var info = new SensorInfo
        {
            Key = key,
            Kind = kind,
            Hardware = hw.Name,
            Type = sensor.SensorType
        };
        _infoCache[key] = info;
        return info;
    }

    private static SensorKind KindFor(HardwareType type) => type switch
    {
        HardwareType.Cpu => SensorKind.Cpu,
        HardwareType.GpuNvidia => SensorKind.Dgpu,
        HardwareType.GpuAmd => SensorKind.Dgpu,
        HardwareType.GpuIntel => SensorKind.Igpu,
        _ => SensorKind.Other
    };

    private static ISensor? PickTemperature(IHardware hw, SensorKind kind)
    {
        var temps = hw.Sensors
            .Where(s => s.SensorType == SensorType.Temperature && s.Value is > 0)
            .ToList();
        if (temps.Count == 0)
            return null;

        string[] preferred = kind == SensorKind.Cpu
            ? new[] { "Core (Tctl/Tdie)", "CPU Package", "Core Max", "Package", "CPU Core", "Core Average" }
            : new[] { "GPU Core", "GPU Temperature", "GPU Hot Spot" };

        foreach (var name in preferred)
        {
            var match = temps.FirstOrDefault(s => s.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
            if (match != null)
                return match;
        }

        return temps.OrderByDescending(s => s.Value).First();
    }

    private static IEnumerable<IHardware> Flatten(IEnumerable<IHardware> hardware)
    {
        foreach (var hw in hardware)
        {
            yield return hw;
            foreach (var sub in Flatten(hw.SubHardware))
                yield return sub;
        }
    }

    private SensorSnapshot ReadDemo()
    {
        double t = (DateTime.Now - _started).TotalSeconds % 300;
        double cpu = t switch
        {
            < 60 => 58 + 24 * (t / 60),
            < 95 => 82 + 16 * ((t - 60) / 35),
            < 115 => 98 + 5 * ((t - 95) / 20),
            < 240 => 103,
            _ => Math.Max(60, 103 - 43 * ((t - 240) / 45))
        };
        double noise = Math.Sin(t * 1.7) * 0.7;
        cpu += noise;

        var values = new List<SensorValue>
        {
            new(new SensorInfo { Key = "demo|cpu", Kind = SensorKind.Cpu, Hardware = "Demo CPU", Type = SensorType.Temperature }, (float)cpu),
            new(new SensorInfo { Key = "demo|dgpu", Kind = SensorKind.Dgpu, Hardware = "Demo RTX 3050", Type = SensorType.Temperature }, (float)Math.Max(35, cpu - 8 + Math.Sin(t * 1.1) * 1.2)),
            new(new SensorInfo { Key = "demo|igpu", Kind = SensorKind.Igpu, Hardware = "Demo iGPU", Type = SensorType.Temperature }, (float)Math.Max(30, cpu - 20 + Math.Sin(t * 0.8) * 1.5)),
            new(new SensorInfo { Key = "demo|fan", Kind = SensorKind.Fan, Hardware = "Demo EC", Type = SensorType.Fan }, (float)(1500 + Math.Max(0, cpu - 45) * 95))
        };

        return new SensorSnapshot
        {
            Values = values,
            Elevated = true,
            Limited = false
        };
    }

    public void Dispose()
    {
        _stop = true;
        try { _thread?.Join(1500); } catch { }
    }
}
