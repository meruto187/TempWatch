using System.Text;

namespace TempWatch.Core;

/// <summary>Writes unexpected exceptions to %APPDATA%\TempWatch\crash.log so users can report them.</summary>
public static class Log
{
    private static readonly object Gate = new();

    public static void Crash(Exception ex, string context = "")
    {
        try
        {
            AppPaths.EnsureAll();
            var sb = new StringBuilder();
            sb.AppendLine($"--- {DateTime.Now:yyyy-MM-dd HH:mm:ss}  v{AppInfo.Version}  {context}");
            sb.AppendLine(ex.ToString());
            sb.AppendLine();
            lock (Gate)
                File.AppendAllText(Path.Combine(AppPaths.DataDir, "crash.log"), sb.ToString(), Encoding.UTF8);
        }
        catch
        {
            // never throw from the logger
        }
    }

    public static void Trace(string message)
    {
#if DEBUG
        try
        {
            AppPaths.EnsureAll();
            lock (Gate)
                File.AppendAllText(Path.Combine(AppPaths.DataDir, "trace.log"),
                    $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}", Encoding.UTF8);
        }
        catch { }
#endif
    }
}
