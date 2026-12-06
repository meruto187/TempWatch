using System.Media;
using TempWatch.Alerts;

namespace TempWatch.Core;

/// <summary>Small generated alert tones (no external wav assets needed).</summary>
public static class SoundBank
{
    private const int SampleRate = 44100;
    private static double _volume = 0.7;
    private static readonly Dictionary<SoundKind, SoundPlayer> Players = new();

    public enum SoundKind { Crit, Danger0, Danger1, Danger2 }

    public static void Configure(double volume)
    {
        volume = Math.Clamp(volume, 0, 1);
        if (Math.Abs(volume - _volume) < 0.01 && Players.Count > 0)
            return;
        _volume = volume;
        Rebuild();
    }

    private static void Rebuild()
    {
        foreach (var p in Players.Values)
        {
            try { p.Stop(); } catch { }
            p.Dispose();
        }
        Players.Clear();

        Players[SoundKind.Crit] = Create(new[] { (880.0, 200) }, 55, harsh: false, gain: 0.55);
        Players[SoundKind.Danger0] = Create(new[] { (988.0, 130), (988.0, 130) }, 55, harsh: true, gain: 0.7);
        Players[SoundKind.Danger1] = Create(new[] { (988.0, 110), (1175.0, 110), (988.0, 110) }, 45, harsh: true, gain: 0.8);
        Players[SoundKind.Danger2] = Create(new[] { (1319.0, 90), (1175.0, 90), (1319.0, 90), (1175.0, 90) }, 35, harsh: true, gain: 0.95);
    }

    public static void Play(Tier tier, int stage)
    {
        if (Players.Count == 0)
            Rebuild();

        var kind = tier switch
        {
            Tier.Crit => SoundKind.Crit,
            Tier.Danger => stage switch
            {
                >= 2 => SoundKind.Danger2,
                1 => SoundKind.Danger1,
                _ => SoundKind.Danger0
            },
            _ => (SoundKind?)null
        };

        if (kind is null || !Players.TryGetValue(kind.Value, out var player))
            return;

        try { player.Play(); } catch { }
    }

    private static SoundPlayer Create((double freq, int ms)[] notes, int gapMs, bool harsh, double gain)
    {
        var samples = new List<short>();
        foreach (var (freq, ms) in notes)
        {
            int count = SampleRate * ms / 1000;
            int attack = SampleRate * 6 / 1000;
            int release = SampleRate * 18 / 1000;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double w = 2 * Math.PI * freq * t;
                double wave = Math.Sin(w);
                if (harsh)
                {
                    wave += 0.32 * Math.Sin(3 * w) + 0.16 * Math.Sin(5 * w);
                    wave = Math.Tanh(wave * 1.4);
                }

                double env = 1.0;
                if (i < attack) env = (double)i / attack;
                else if (i > count - release) env = Math.Max(0, (double)(count - i) / release);

                double v = wave * env * gain * _volume;
                samples.Add((short)Math.Clamp(v * short.MaxValue, short.MinValue, short.MaxValue));
            }
            int gap = SampleRate * gapMs / 1000;
            for (int i = 0; i < gap; i++)
                samples.Add(0);
        }

        return new SoundPlayer(new MemoryStream(BuildWav(samples)));
    }

    private static byte[] BuildWav(List<short> samples)
    {
        int dataSize = samples.Count * 2;
        var ms = new MemoryStream(44 + dataSize);
        var w = new BinaryWriter(ms);
        w.Write(new[] { 'R', 'I', 'F', 'F' });
        w.Write(36 + dataSize);
        w.Write(new[] { 'W', 'A', 'V', 'E' });
        w.Write(new[] { 'f', 'm', 't', ' ' });
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(SampleRate);
        w.Write(SampleRate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write(new[] { 'd', 'a', 't', 'a' });
        w.Write(dataSize);
        foreach (var s in samples)
            w.Write(s);
        w.Flush();
        return ms.ToArray();
    }
}
