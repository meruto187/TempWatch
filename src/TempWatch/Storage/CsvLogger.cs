using System.Globalization;
using System.Text;
using TempWatch.Core;
using TempWatch.Sensors;

namespace TempWatch.Storage;

public sealed class CsvLogger
{
    private DateTime _lastWrite = DateTime.MinValue;
    private const int IntervalSeconds = 10;

    public static string CurrentFile =>
        Path.Combine(AppPaths.LogDir, $"temps-{DateTime.Now:yyyy-MM}.csv");

    public void MaybeWrite(SensorSnapshot snapshot)
    {
        var now = DateTime.Now;
        if ((now - _lastWrite).TotalSeconds < IntervalSeconds)
            return;
        _lastWrite = now;

        try
        {
            AppPaths.EnsureDir(AppPaths.LogDir);
            var file = CurrentFile;
            bool isNew = !File.Exists(file);

            var sb = new StringBuilder();
            if (isNew)
                sb.AppendLine("time,cpu_c,dgpu_c,igpu_c,fan_rpm");

            static string Num(double? v) =>
                v.HasValue ? v.Value.ToString("0.0", CultureInfo.InvariantCulture) : "";

            sb.Append(snapshot.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.Append(',').Append(Num(snapshot.TempOf(SensorKind.Cpu)));
            sb.Append(',').Append(Num(snapshot.TempOf(SensorKind.Dgpu)));
            sb.Append(',').Append(Num(snapshot.TempOf(SensorKind.Igpu)));
            sb.Append(',').Append(Num(snapshot.Fan?.Value));
            sb.AppendLine();

            File.AppendAllText(file, sb.ToString(), Encoding.UTF8);
        }
        catch
        {
            // logging must never break monitoring
        }
    }
}
