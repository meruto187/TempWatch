using System.Diagnostics;
using System.Security.Principal;

namespace TempWatch.Core;

public static class AppPaths
{
    public static string DataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TempWatch");

    public static string LogDir => Path.Combine(DataDir, "logs");
    public static string DiagnosticDir => Path.Combine(DataDir, "diagnostics");
    public static string SettingsFile => Path.Combine(DataDir, "settings.json");

    public static string EnsureDir(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void EnsureAll()
    {
        EnsureDir(DataDir);
        EnsureDir(LogDir);
        EnsureDir(DiagnosticDir);
    }
}

public static class AppInfo
{
    public const string Name = "TempWatch";
    public const string Version = "0.1.1";
    public const string RepoUrl = "https://github.com/meruto187/TempWatch";
}

public static class Elevation
{
    public static bool IsElevated
    {
        get
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>Relaunches the current executable elevated. Returns false when the user cancels UAC.</summary>
    public static bool TryRelaunchElevated(string[] args)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe))
                return false;

            var psi = new ProcessStartInfo
            {
                FileName = exe,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = AppContext.BaseDirectory
            };
            foreach (var a in args)
                psi.ArgumentList.Add(a);

            Process.Start(psi);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
