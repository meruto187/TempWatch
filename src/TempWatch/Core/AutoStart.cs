using System.Diagnostics;
using System.Security.Principal;
using System.Text;
using System.Xml;

namespace TempWatch.Core;

/// <summary>Registers a Task Scheduler job (highest privileges) so the app starts without a UAC prompt.</summary>
public static class AutoStart
{
    private const string TaskName = "TempWatch";

    public static bool IsEnabled()
    {
        try
        {
            var (code, _) = Run("schtasks.exe", $"/Query /TN \"{TaskName}\"");
            return code == 0;
        }
        catch { return false; }
    }

    public static bool SetEnabled(bool enabled, Action<string>? error = null)
    {
        try
        {
            if (!enabled)
            {
                Run("schtasks.exe", $"/Delete /TN \"{TaskName}\" /F");
                return !IsEnabled();
            }

            if (!Elevation.IsElevated)
            {
                error?.Invoke(Loc.T("settings.startupFailed"));
                return false;
            }

            var exe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "TempWatch.exe");
            var user = WindowsIdentity.GetCurrent().Name;
            var xml = BuildTaskXml(exe, user);
            var tmp = Path.Combine(Path.GetTempPath(), "tempwatch-task.xml");
            File.WriteAllText(tmp, xml, Encoding.Unicode);

            var (code, output) = Run("schtasks.exe", $"/Create /TN \"{TaskName}\" /XML \"{tmp}\" /F");
            try { File.Delete(tmp); } catch { }

            bool ok = code == 0 && IsEnabled();
            if (!ok)
                error?.Invoke(string.IsNullOrWhiteSpace(output) ? Loc.T("settings.startupFailed") : output.Trim());
            return ok;
        }
        catch (Exception ex)
        {
            error?.Invoke(ex.Message);
            return false;
        }
    }

    private static string BuildTaskXml(string exe, string user)
    {
        var doc = new XmlDocument();
        doc.AppendChild(doc.CreateXmlDeclaration("1.0", "UTF-16", null));

        var task = doc.CreateElement("Task", "http://schemas.microsoft.com/windows/2004/02/mit/task");
        task.SetAttribute("version", "1.2");
        doc.AppendChild(task);

        var reg = doc.CreateElement("RegistrationInfo", task.NamespaceURI);
        var desc = doc.CreateElement("Description", task.NamespaceURI);
        desc.InnerText = "TempWatch temperature monitor";
        reg.AppendChild(desc);
        task.AppendChild(reg);

        var triggers = doc.CreateElement("Triggers", task.NamespaceURI);
        var logon = doc.CreateElement("LogonTrigger", task.NamespaceURI);
        var enabled = doc.CreateElement("Enabled", task.NamespaceURI);
        enabled.InnerText = "true";
        var userId = doc.CreateElement("UserId", task.NamespaceURI);
        userId.InnerText = user;
        logon.AppendChild(enabled);
        logon.AppendChild(userId);
        triggers.AppendChild(logon);
        task.AppendChild(triggers);

        var principals = doc.CreateElement("Principals", task.NamespaceURI);
        var principal = doc.CreateElement("Principal", task.NamespaceURI);
        principal.SetAttribute("id", "Author");
        var pUser = doc.CreateElement("UserId", task.NamespaceURI);
        pUser.InnerText = user;
        var logonType = doc.CreateElement("LogonType", task.NamespaceURI);
        logonType.InnerText = "InteractiveToken";
        var runLevel = doc.CreateElement("RunLevel", task.NamespaceURI);
        runLevel.InnerText = "HighestAvailable";
        principal.AppendChild(pUser);
        principal.AppendChild(logonType);
        principal.AppendChild(runLevel);
        principals.AppendChild(principal);
        task.AppendChild(principals);

        var settings = doc.CreateElement("Settings", task.NamespaceURI);
        void Add(string name, string value)
        {
            var el = doc.CreateElement(name, task.NamespaceURI);
            el.InnerText = value;
            settings.AppendChild(el);
        }
        Add("MultipleInstancesPolicy", "IgnoreNew");
        Add("DisallowStartIfOnBatteries", "false");
        Add("StopIfGoingOnBatteries", "false");
        Add("AllowHardTerminate", "true");
        Add("StartWhenAvailable", "true");
        Add("ExecutionTimeLimit", "PT0S");
        Add("Enabled", "true");
        task.AppendChild(settings);

        var actions = doc.CreateElement("Actions", task.NamespaceURI);
        actions.SetAttribute("Context", "Author");
        var exec = doc.CreateElement("Exec", task.NamespaceURI);
        var command = doc.CreateElement("Command", task.NamespaceURI);
        command.InnerText = exe;
        var arguments = doc.CreateElement("Arguments", task.NamespaceURI);
        arguments.InnerText = "--minimized";
        exec.AppendChild(command);
        exec.AppendChild(arguments);
        actions.AppendChild(exec);
        task.AppendChild(actions);

        return doc.OuterXml;
    }

    private static (int code, string output) Run(string exe, string args)
    {
        var psi = new ProcessStartInfo(exe, args)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var p = Process.Start(psi);
        if (p == null)
            return (-1, "");
        string stdout = p.StandardOutput.ReadToEnd();
        string stderr = p.StandardError.ReadToEnd();
        if (!p.WaitForExit(8000))
        {
            try { p.Kill(); } catch { }
            return (-1, "timeout");
        }
        return (p.ExitCode, string.IsNullOrWhiteSpace(stdout) ? stderr : stdout);
    }
}
