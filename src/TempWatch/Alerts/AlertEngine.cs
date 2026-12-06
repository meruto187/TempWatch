using TempWatch.Core;
using TempWatch.Sensors;

namespace TempWatch.Alerts;

public enum Tier { Normal, Warn, Crit, Danger }

public sealed record AlertEvent(SensorValue Sensor, Tier Tier, int Stage, double Threshold, bool Escalation);

public sealed class AlertEngine
{
    private sealed class State
    {
        public Tier Tier = Tier.Normal;
        public DateTime? DangerSince;
        public DateTime LastNotify = DateTime.MinValue;
        public int Stage;
    }

    private const double Hysteresis = 3.0;
    private readonly Dictionary<string, State> _states = new();

    public Tier Overall { get; private set; } = Tier.Normal;
    public event Action<AlertEvent>? AlertRaised;

    public void Evaluate(SensorSnapshot snapshot, IReadOnlyList<RuleSettings> rules)
    {
        var ruleMap = new Dictionary<string, RuleSettings>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rules)
            ruleMap[r.Key] = r;

        Tier overall = Tier.Normal;
        var now = snapshot.Time;

        foreach (var sensor in snapshot.Values)
        {
            if (sensor.Info.Type != LibreHardwareMonitor.Hardware.SensorType.Temperature)
                continue;

            if (!ruleMap.TryGetValue(sensor.Info.Key, out var rule) || !rule.Enabled || sensor.Value is not float value)
                continue;

            if (!_states.TryGetValue(sensor.Info.Key, out var state))
                _states[sensor.Info.Key] = state = new State();

            double warn = rule.Warn, crit = rule.Crit, danger = rule.Danger;
            Tier raw = value >= danger ? Tier.Danger
                : value >= crit ? Tier.Crit
                : value >= warn ? Tier.Warn
                : Tier.Normal;

            if (raw > state.Tier)
            {
                state.Tier = raw;
                state.LastNotify = now;
                if (raw == Tier.Danger)
                {
                    state.DangerSince = now;
                    state.Stage = 0;
                }
                Raise(sensor, raw, 0, ThresholdFor(raw, rule), escalation: false);
            }
            else if (raw < state.Tier)
            {
                double current = ThresholdFor(state.Tier, rule);
                if (value <= current - Hysteresis)
                {
                    state.Tier = raw;
                    state.DangerSince = null;
                    state.Stage = 0;
                }
            }
            else if (state.Tier == Tier.Danger && state.DangerSince is DateTime since)
            {
                double elapsed = (now - since).TotalSeconds;
                int stage = elapsed >= 180 ? 2 : elapsed >= 60 ? 1 : 0;

                if (stage > state.Stage)
                {
                    state.Stage = stage;
                    state.LastNotify = now;
                    Raise(sensor, Tier.Danger, stage, danger, escalation: true);
                }
                else if (stage == 2 && (now - state.LastNotify).TotalSeconds >= 30)
                {
                    state.LastNotify = now;
                    Raise(sensor, Tier.Danger, stage, danger, escalation: true);
                }
            }

            if (state.Tier > overall)
                overall = state.Tier;
        }

        Overall = overall;
    }

    private static double ThresholdFor(Tier tier, RuleSettings rule) => tier switch
    {
        Tier.Danger => rule.Danger,
        Tier.Crit => rule.Crit,
        Tier.Warn => rule.Warn,
        _ => 0
    };

    private void Raise(SensorValue sensor, Tier tier, int stage, double threshold, bool escalation)
    {
        try { AlertRaised?.Invoke(new AlertEvent(sensor, tier, stage, threshold, escalation)); }
        catch { }
    }

    public void Reset()
    {
        _states.Clear();
        Overall = Tier.Normal;
    }
}
