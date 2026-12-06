using TempWatch.Core;
using TempWatch.Diagnostics;
using TempWatch.UI;

namespace TempWatch;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        bool demo = args.Any(a => a.Equals("--demo", StringComparison.OrdinalIgnoreCase));
        bool probe = args.Any(a => a.Equals("--probe", StringComparison.OrdinalIgnoreCase));
        bool noElevate = args.Any(a => a.Equals("--no-elevate", StringComparison.OrdinalIgnoreCase));
        bool showPanel = args.Any(a => a.Equals("--show-panel", StringComparison.OrdinalIgnoreCase));
        bool testNotify = args.Any(a => a.Equals("--test-notify", StringComparison.OrdinalIgnoreCase));
        bool noWizard = args.Any(a => a.Equals("--no-wizard", StringComparison.OrdinalIgnoreCase));
        bool testTips = args.Any(a => a.Equals("--test-tips", StringComparison.OrdinalIgnoreCase));
        bool testSettings = args.Any(a => a.Equals("--test-settings", StringComparison.OrdinalIgnoreCase));
        bool testWizard = args.Any(a => a.Equals("--test-wizard", StringComparison.OrdinalIgnoreCase));
        bool pinPanel = args.Any(a => a.Equals("--pin-panel", StringComparison.OrdinalIgnoreCase));

        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => Log.Crash(e.Exception, "UI thread");
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Log.Crash(e.ExceptionObject as Exception ?? new Exception("unknown"), "AppDomain");

        Log.Trace($"start args=[{string.Join(' ', args)}]");

        Fonts.Load();
        Application.SetDefaultFont(Fonts.Regular(9.75f));
        AppPaths.EnsureAll();
        Log.Trace("fonts+paths ok");

        if (!demo && !noElevate && !Elevation.IsElevated)
        {
            if (Elevation.TryRelaunchElevated(args))
                return 0;
            // UAC cancelled: keep running in limited mode.
        }

        using var mutex = new Mutex(true, @"Local\TempWatch.SingleInstance", out bool created);
        Log.Trace($"mutex created={created}");
        if (!created)
            return 0;

        var settings = SettingsStore.Load();
        Loc.SetLanguage(settings.Language);
        Theme.Apply(ThemeModeExtensions.Parse(settings.Theme), notify: false);
        SoundBank.Configure(settings.Volume);
        Log.Trace("settings ok");

        if (probe)
        {
            Probe.Generate();
            return 0;
        }

        try
        {
            Log.Trace("creating TrayContext");
            using var context = new TrayContext(settings, demo, showPanel, testNotify, noWizard,
                testTips, testSettings, testWizard, pinPanel);
            Log.Trace("running message loop");
            Application.Run(context);
            Log.Trace("message loop ended");
            return 0;
        }
        catch (Exception ex)
        {
            Log.Crash(ex, "Main");
            return 1;
        }
    }
}
