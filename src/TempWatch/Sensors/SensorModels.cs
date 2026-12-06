using LibreHardwareMonitor.Hardware;

namespace TempWatch.Sensors;

public enum SensorKind { Cpu, Dgpu, Igpu, Gpu, Fan, Other }

public sealed class SensorInfo
{
    public required string Key { get; init; }
    public required SensorKind Kind { get; init; }
    public required string Hardware { get; init; }
    public required SensorType Type { get; init; }
}

public sealed record SensorValue(SensorInfo Info, float? Value)
{
    public double? Temp => Value.HasValue ? Value.Value : null;
}

public sealed class SensorSnapshot
{
    public DateTime Time { get; init; } = DateTime.Now;
    public IReadOnlyList<SensorValue> Values { get; init; } = Array.Empty<SensorValue>();
    public bool Elevated { get; init; }
    public bool Limited { get; init; }
    public string? Error { get; init; }

    public SensorValue? Find(SensorKind kind) =>
        Values.FirstOrDefault(v => v.Info.Kind == kind && v.Info.Type == SensorType.Temperature);

    public IEnumerable<SensorValue> Temperatures =>
        Values.Where(v => v.Info.Type == SensorType.Temperature);

    public SensorValue? Fan =>
        Values.FirstOrDefault(v => v.Info.Type == SensorType.Fan);

    public double? TempOf(SensorKind kind) => Find(kind)?.Temp;
}
