using System.Text;
using LibreHardwareMonitor.Hardware;
using TempWatch.Core;

namespace TempWatch.Diagnostics;

public static class Probe
{
    public static string Generate()
    {
        var sb = new StringBuilder();
        sb.AppendLine("TempWatch diagnostics");
        sb.AppendLine("====================");
        sb.AppendLine($"Version : {AppInfo.Version}");
        sb.AppendLine($"Time    : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"OS      : {Environment.OSVersion}");
        sb.AppendLine($"Admin   : {Elevation.IsElevated}");
        sb.AppendLine($"Runtime : {Environment.Version}");
        sb.AppendLine();

        try
        {
            var computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsMotherboardEnabled = true,
                IsControllerEnabled = true,
                IsStorageEnabled = true,
                IsMemoryEnabled = false,
                IsNetworkEnabled = false,
                IsPsuEnabled = false,
                IsBatteryEnabled = false
            };

            computer.Open();
            foreach (var hw in Flatten(computer.Hardware))
                hw.Update();

            foreach (var hw in Flatten(computer.Hardware))
            {
                sb.AppendLine($"[{hw.HardwareType}] {hw.Name}  ({hw.Identifier})");
                foreach (var sensor in hw.Sensors.OrderBy(s => s.SensorType).ThenBy(s => s.Name))
                {
                    string value = sensor.Value.HasValue
                        ? sensor.Value.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
                        : "n/a";
                    sb.AppendLine($"    {sensor.SensorType,-12} {sensor.Name,-38} = {value}");
                }
                sb.AppendLine();
            }

            computer.Close();
        }
        catch (Exception ex)
        {
            sb.AppendLine("ERROR while reading sensors:");
            sb.AppendLine(ex.ToString());
        }

        try
        {
            AppPaths.EnsureAll();
            var path = Path.Combine(AppPaths.DiagnosticDir, $"sensors-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            File.Copy(path, Path.Combine(AppPaths.DiagnosticDir, "sensors.txt"), true);
            return path;
        }
        catch
        {
            return "";
        }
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
}
