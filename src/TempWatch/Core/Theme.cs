using Microsoft.Win32;
using TempWatch.Alerts;

namespace TempWatch.Core;

public static class Theme
{
    public static bool IsDark { get; private set; } = true;
    public static ThemeMode Mode { get; private set; } = ThemeMode.System;

    // surfaces
    public static Color Bg { get; private set; }
    public static Color Bg2 { get; private set; }
    public static Color Card { get; private set; }
    public static Color CardHover { get; private set; }
    public static Color Border { get; private set; }
    public static Color Text { get; private set; }
    public static Color Muted { get; private set; }
    public static Color Track { get; private set; }
    public static Color BtnBg { get; private set; }
    public static Color BtnBorder { get; private set; }

    // accents
    public static Color Green { get; private set; }
    public static Color Amber { get; private set; }
    public static Color Red { get; private set; }

    public static event Action? Changed;

    public static void Apply(ThemeMode mode, bool notify = true)
    {
        bool modeChanged = Mode != mode;
        Mode = mode;
        bool dark = mode switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => SystemUsesDark()
        };

        bool changed = dark != IsDark || modeChanged;
        IsDark = dark;

        if (dark)
        {
            Bg = Color.FromArgb(35, 38, 45);
            Bg2 = Color.FromArgb(27, 30, 37);
            Card = Color.FromArgb(42, 46, 55);
            CardHover = Color.FromArgb(50, 55, 65);
            Border = Color.FromArgb(54, 59, 70);
            Text = Color.FromArgb(233, 237, 243);
            Muted = Color.FromArgb(152, 161, 176);
            Track = Color.FromArgb(60, 66, 78);
            BtnBg = Color.FromArgb(52, 57, 68);
            BtnBorder = Color.FromArgb(71, 78, 92);
            Green = Color.FromArgb(63, 185, 80);
            Amber = Color.FromArgb(227, 160, 8);
            Red = Color.FromArgb(229, 72, 77);
        }
        else
        {
            Bg = Color.FromArgb(247, 248, 250);
            Bg2 = Color.FromArgb(238, 240, 244);
            Card = Color.FromArgb(255, 255, 255);
            CardHover = Color.FromArgb(244, 246, 249);
            Border = Color.FromArgb(219, 224, 232);
            Text = Color.FromArgb(30, 35, 43);
            Muted = Color.FromArgb(111, 120, 135);
            Track = Color.FromArgb(226, 231, 238);
            BtnBg = Color.FromArgb(233, 237, 243);
            BtnBorder = Color.FromArgb(214, 220, 229);
            Green = Color.FromArgb(26, 127, 55);
            Amber = Color.FromArgb(185, 126, 0);
            Red = Color.FromArgb(198, 40, 40);
        }

        if (changed)
            Changed?.Invoke();
    }

    public static bool SystemUsesDark()
    {
        try
        {
            var v = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1);
            return v is int i && i == 0;
        }
        catch
        {
            return true;
        }
    }

    public static Color TierColor(Tier tier) => tier switch
    {
        Tier.Warn => Amber,
        Tier.Crit => Red,
        Tier.Danger => Red,
        _ => Green
    };

    public static string TierKey(Tier tier) => tier switch
    {
        Tier.Warn => "warn",
        Tier.Crit => "crit",
        Tier.Danger => "danger",
        _ => "normal"
    };

    public static Color WithAlpha(Color c, int alpha) => Color.FromArgb(alpha, c);
}

public enum ThemeMode { System, Light, Dark }

public static class ThemeModeExtensions
{
    public static string ToCode(this ThemeMode m) => m switch
    {
        ThemeMode.Light => "light",
        ThemeMode.Dark => "dark",
        _ => "system"
    };

    public static ThemeMode Parse(string? code) => code?.ToLowerInvariant() switch
    {
        "light" => ThemeMode.Light,
        "dark" => ThemeMode.Dark,
        _ => ThemeMode.System
    };
}
