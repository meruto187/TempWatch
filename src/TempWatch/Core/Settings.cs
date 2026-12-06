using System.Text.Json;
using System.Text.Json.Serialization;
using TempWatch.Sensors;

namespace TempWatch.Core;

public sealed class RuleSettings
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Hardware { get; set; } = "";
    public string Kind { get; set; } = "Other";
    public bool Enabled { get; set; } = true;
    public double Warn { get; set; } = 80;
    public double Crit { get; set; } = 90;
    public double Danger { get; set; } = 100;

    [JsonIgnore]
    public SensorKind KindValue =>
        Enum.TryParse<SensorKind>(Kind, true, out var k) ? k : SensorKind.Other;
}

public sealed class AppSettings
{
    public string Language { get; set; } = "tr";
    public string Theme { get; set; } = "system";
    public int PollSeconds { get; set; } = 2;
    public bool SoundEnabled { get; set; } = true;
    public double Volume { get; set; } = 0.7;
    public bool CsvEnabled { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public bool FirstRunDone { get; set; }
    public DateTime? SnoozedUntil { get; set; }
    public List<RuleSettings> Rules { get; set; } = new();

    [JsonIgnore]
    public bool IsSnoozed => SnoozedUntil.HasValue && SnoozedUntil.Value > DateTime.Now;

    public static AppSettings CreateDefault() => new();

    public static (double warn, double crit, double danger) DefaultThresholds(SensorKind kind) => kind switch
    {
        SensorKind.Cpu => (80, 90, 100),
        SensorKind.Dgpu => (78, 87, 95),
        SensorKind.Igpu => (80, 90, 100),
        _ => (80, 90, 100)
    };

    public static (double warn, double crit, double danger) PresetThresholds(SensorKind kind, string preset)
    {
        bool cpu = kind is SensorKind.Cpu or SensorKind.Igpu or SensorKind.Other;
        return preset switch
        {
            "cool" => cpu ? (75, 85, 95) : (72, 82, 92),
            "extreme" => cpu ? (90, 98, 105) : (85, 93, 100),
            _ => DefaultThresholds(kind)
        };
    }

    public RuleSettings? RuleFor(string key) =>
        Rules.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>Adds a rule for every detected temperature sensor that does not have one yet.</summary>
    public bool EnsureRules(IEnumerable<SensorInfo> sensors)
    {
        bool changed = false;
        foreach (var s in sensors)
        {
            if (s.Type != LibreHardwareMonitor.Hardware.SensorType.Temperature)
                continue;
            if (RuleFor(s.Key) != null)
                continue;

            var (warn, crit, danger) = DefaultThresholds(s.Kind);
            Rules.Add(new RuleSettings
            {
                Key = s.Key,
                DisplayName = Loc.SensorKindName(s.Kind),
                Hardware = s.Hardware,
                Kind = s.Kind.ToString(),
                Warn = warn,
                Crit = crit,
                Danger = danger
            });
            changed = true;
        }
        return changed;
    }
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var json = File.ReadAllText(AppPaths.SettingsFile);
                var s = JsonSerializer.Deserialize<AppSettings>(json, Options);
                if (s != null)
                {
                    s.PollSeconds = Math.Clamp(s.PollSeconds, 1, 10);
                    s.Volume = Math.Clamp(s.Volume, 0, 1);
                    s.Rules ??= new List<RuleSettings>();
                    return s;
                }
            }
        }
        catch
        {
            // fall back to defaults, keep a backup of the broken file
            try
            {
                if (File.Exists(AppPaths.SettingsFile))
                    File.Copy(AppPaths.SettingsFile, AppPaths.SettingsFile + ".bad", true);
            }
            catch { }
        }
        return AppSettings.CreateDefault();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            AppPaths.EnsureAll();
            var json = JsonSerializer.Serialize(settings, Options);
            File.WriteAllText(AppPaths.SettingsFile, json);
        }
        catch
        {
            // settings failures must never take the app down
        }
    }
}
