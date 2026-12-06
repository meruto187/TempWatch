using System.Diagnostics;
using TempWatch.Alerts;
using TempWatch.Core;
using TempWatch.Diagnostics;
using TempWatch.Sensors;
using TempWatch.Storage;

namespace TempWatch.UI;

public sealed class TrayContext : ApplicationContext
{
    private readonly AppSettings _settings;
    private readonly bool _demo;
    private readonly Control _marshal = new();
    private readonly AlertEngine _alerts = new();
    private readonly CsvLogger _csv = new();
    private readonly List<float> _history = new();
    private readonly List<AlertEvent> _pending = new();
    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _blink = new() { Interval = 600 };
    private readonly System.Windows.Forms.Timer _themeTimer = new() { Interval = 3000 };

    private SensorService _sensors;
    private NotificationForm? _notification;
    private DashboardForm? _dash;
    private TipsForm? _tips;
    private SensorSnapshot? _last;
    private AlertEvent? _lastAlert;
    private Tier _currentTier = Tier.Normal;
    private bool _blinkOn;
    private bool _wizardShown;
    private bool _settingsOpen;
    private int _appliedPollSeconds;
    private readonly bool _pinPanel;

    private ToolStripMenuItem? _snoozeItem;
    private ToolStripMenuItem? _startupItem;
    private ToolStripMenuItem? _langTr;
    private ToolStripMenuItem? _langEn;
    private readonly Dictionary<string, ToolStripMenuItem> _themeItems = new();

    public TrayContext(AppSettings settings, bool demo, bool showPanel = false, bool testNotify = false,
        bool noWizard = false, bool testTips = false, bool testSettings = false, bool testWizard = false,
        bool pinPanel = false)
    {
        _settings = settings;
        _demo = demo;
        _pinPanel = pinPanel;
        _appliedPollSeconds = settings.PollSeconds;
        _marshal.CreateControl();

        if (noWizard)
            _settings.FirstRunDone = true;

        Theme.Changed += OnThemeChanged;

        _tray = new NotifyIcon
        {
            Icon = TrayIconFactory.Create(Tier.Normal),
            Text = "TempWatch",
            Visible = true,
            ContextMenuStrip = BuildMenu()
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                TogglePanel();
        };
        _tray.DoubleClick += (_, _) => TogglePanel();

        _blink.Tick += (_, _) =>
        {
            _blinkOn = !_blinkOn;
            SetIcon(Tier.Danger, _blinkOn);
        };

        _themeTimer.Tick += (_, _) =>
        {
            if (ThemeModeExtensions.Parse(_settings.Theme) == ThemeMode.System)
                Theme.Apply(ThemeMode.System);
        };
        _themeTimer.Start();

        _alerts.AlertRaised += a => _pending.Add(a);

        _sensors = new SensorService(demo, _settings.PollSeconds);
        _sensors.Updated += OnSensorsUpdated;
        _sensors.Start();

        SoundBank.Configure(_settings.Volume);

        if (showPanel || testNotify || testTips || testSettings || testWizard)
        {
            var timer = new System.Windows.Forms.Timer { Interval = 2200 };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                timer.Dispose();
                Log.Trace("dev timer fired");
                if (testTips)
                {
                    ShowTips();
                }
                else if (testSettings)
                {
                    OpenSettings();
                }
                else if (testWizard)
                {
                    ShowWizard(_last ?? new SensorSnapshot());
                }
                else if (testNotify)
                {
                    var sensor = new SensorValue(
                        new SensorInfo
                        {
                            Key = "demo|cpu",
                            Kind = SensorKind.Cpu,
                            Hardware = "Demo CPU",
                            Type = LibreHardwareMonitor.Hardware.SensorType.Temperature
                        }, 101);
                    ShowNotification(new AlertEvent(sensor, Tier.Danger, 0, 100, false), _last ??
                        new SensorSnapshot { Values = new[] { sensor } });
                }
                else
                {
                    TogglePanel();
                }
            };
            timer.Start();
        }
    }

    private void OnSensorsUpdated(SensorSnapshot snapshot)
    {
        try { _marshal.BeginInvoke((Action)(() => HandleSnapshot(snapshot))); } catch { }
    }

    private void HandleSnapshot(SensorSnapshot snapshot)
    {
        _last = snapshot;

        if (snapshot.Values.Count > 0 && _settings.EnsureRules(snapshot.Values.Select(v => v.Info)))
            SettingsStore.Save(_settings);

        _pending.Clear();
        _alerts.Evaluate(snapshot, _settings.Rules);
        var alerts = _pending.ToList();

        UpdateTray(snapshot);
        UpdateHistory(snapshot);

        if (_settings.CsvEnabled)
            _csv.MaybeWrite(snapshot);

        if (_settings.IsSnoozed && _settings.SnoozedUntil is DateTime until && until <= DateTime.Now)
        {
            _settings.SnoozedUntil = null;
            SettingsStore.Save(_settings);
            _dash?.SetSnoozed(false);
        }

        _dash?.UpdateSnapshot(snapshot, _history);

        if (!_settings.FirstRunDone && !_wizardShown)
        {
            _wizardShown = true;
            ShowWizard(snapshot);
            return;
        }

        if (!_settings.IsSnoozed)
        {
            var top = alerts
                .OrderByDescending(a => a.Tier)
                .ThenByDescending(a => a.Stage)
                .FirstOrDefault();
            if (top != null)
                ShowNotification(top, snapshot);
        }
    }

    private void UpdateHistory(SensorSnapshot snapshot)
    {
        double? temp = snapshot.TempOf(SensorKind.Cpu);
        temp ??= snapshot.Temperatures.FirstOrDefault(v => v.Value.HasValue)?.Temp;
        if (temp is not double t)
            return;

        _history.Add((float)t);
        while (_history.Count > 300)
            _history.RemoveAt(0);
    }

    private void UpdateTray(SensorSnapshot snapshot)
    {
        _currentTier = _alerts.Overall;

        string text;
        var cpu = snapshot.TempOf(SensorKind.Cpu);
        var dgpu = snapshot.TempOf(SensorKind.Dgpu);
        var igpu = snapshot.TempOf(SensorKind.Igpu);

        if (cpu == null && dgpu == null && igpu == null)
        {
            text = "TempWatch — " + (snapshot.Limited ? Loc.T("panel.limited") : Loc.T("panel.waiting"));
        }
        else
        {
            var parts = new List<string>();
            if (cpu is double c) parts.Add(Loc.T("sensor.cpu") + " " + c.ToString("0") + "°");
            if (dgpu is double d) parts.Add(Loc.T("sensor.dgpu") + " " + d.ToString("0") + "°");
            if (igpu is double i) parts.Add(Loc.T("sensor.igpu") + " " + i.ToString("0") + "°");
            text = string.Join("  ·  ", parts);
        }

        _tray.Text = text.Length > 63 ? text[..63] : text;

        if (_currentTier == Tier.Danger)
        {
            if (!_blink.Enabled)
            {
                _blinkOn = false;
                _blink.Start();
            }
        }
        else
        {
            _blink.Stop();
            _blinkOn = false;
            SetIcon(_currentTier, false);
        }
    }

    private void SetIcon(Tier tier, bool dim)
    {
        var icon = TrayIconFactory.Create(tier, dim);
        var old = _tray.Icon;
        _tray.Icon = icon;
        old?.Dispose();
    }

    private void SetIconsForTheme()
    {
        SetIcon(_currentTier, _blinkOn);
    }

    private static string BuildTempsBody(SensorSnapshot snapshot, SensorValue alertSensor)
    {
        var parts = new List<string>();

        string first = Loc.SensorKindName(alertSensor.Info.Kind) + " " +
                       (alertSensor.Temp is double t ? t.ToString("0") : "—") + "°C";
        parts.Add(first);

        var second = snapshot.Temperatures
            .Where(v => v.Value.HasValue && v.Info.Key != alertSensor.Info.Key)
            .OrderBy(v => v.Info.Kind switch
            {
                SensorKind.Cpu => 0,
                SensorKind.Dgpu => 1,
                SensorKind.Igpu => 2,
                _ => 3
            })
            .FirstOrDefault();

        if (second != null)
            parts.Add(Loc.SensorKindName(second.Info.Kind) + " " + second.Value!.Value.ToString("0") + "°C");

        return string.Join("  ·  ", parts);
    }

    private void ShowNotification(AlertEvent alert, SensorSnapshot snapshot)
    {
        _lastAlert = alert;

        string title = alert.Tier switch
        {
            Tier.Warn => Loc.T("notif.warn.title", Loc.SensorKindName(alert.Sensor.Info.Kind)),
            Tier.Crit => Loc.T("notif.crit.title", Loc.SensorKindName(alert.Sensor.Info.Kind)),
            _ => Loc.T("notif.danger.title", alert.Threshold.ToString("0"))
        };

        string body = BuildTempsBody(snapshot, alert.Sensor);
        if (alert.Escalation && alert.Tier == Tier.Danger)
            body = Loc.T("notif.danger.sustained", alert.Threshold.ToString("0")) + "  ·  " + body;

        _notification ??= CreateNotification();
        _notification.ShowAlert(title, body, alert.Tier);

        if (_settings.SoundEnabled && alert.Tier >= Tier.Crit)
            SoundBank.Play(alert.Tier, alert.Stage);
    }

    private NotificationForm CreateNotification()
    {
        var form = new NotificationForm();
        form.Clicked += ShowTips;
        return form;
    }

    private void ShowTips()
    {
        if (_tips is { IsDisposed: false })
        {
            _tips.Activate();
            return;
        }

        var sensor = _lastAlert?.Sensor;
        if (sensor == null && _last != null)
            sensor = _last.Temperatures.Where(v => v.Value.HasValue)
                .OrderByDescending(v => v.Value).FirstOrDefault();

        var tier = _lastAlert?.Tier ?? _alerts.Overall;
        _tips = new TipsForm(
            sensor != null ? Loc.SensorKindName(sensor.Info.Kind) : Loc.T("sensor.cpu"),
            sensor?.Temp,
            tier,
            SnoozeTenMinutes);

        _tips.FormClosed += (_, _) => _tips = null;
        _tips.Show();
    }

    private void EnsureDashboard()
    {
        if (_dash is { IsDisposed: false })
            return;

        _dash = new DashboardForm(_settings) { PinOpen = _pinPanel };
        _dash.SnoozeRequested += ToggleSnooze;
        _dash.SettingsRequested += OpenSettings;
        _dash.CsvToggleRequested += ToggleCsv;
        _dash.TipsRequested += ShowTips;

        if (_last != null)
            _dash.UpdateSnapshot(_last, _history);
    }

    private void TogglePanel()
    {
        EnsureDashboard();
        _dash!.ToggleNearTray();
    }

    private void ToggleSnooze() => SnoozeTenMinutes();

    private void SnoozeTenMinutes()
    {
        if (_settings.IsSnoozed)
            _settings.SnoozedUntil = null;
        else
            _settings.SnoozedUntil = DateTime.Now.AddMinutes(10);

        SettingsStore.Save(_settings);
        _dash?.SetSnoozed(_settings.IsSnoozed);
        UpdateMenuChecks();
    }

    private void ToggleCsv()
    {
        _settings.CsvEnabled = !_settings.CsvEnabled;
        SettingsStore.Save(_settings);
        _dash?.SetCsvState(_settings.CsvEnabled);
    }

    private void OpenSettings()
    {
        if (_settingsOpen)
            return;

        _settingsOpen = true;
        try
        {
            using var form = new SettingsForm(_settings);
            if (form.ShowDialog() == DialogResult.OK)
                ApplySettings();
        }
        finally
        {
            _settingsOpen = false;
        }
    }

    private void ApplySettings()
    {
        Loc.SetLanguage(_settings.Language);
        Theme.Apply(ThemeModeExtensions.Parse(_settings.Theme));
        SoundBank.Configure(_settings.SoundEnabled ? _settings.Volume : 0.0);

        if (_settings.PollSeconds != _appliedPollSeconds)
            RestartSensors();

        SettingsStore.Save(_settings);

        _tray.ContextMenuStrip?.Dispose();
        _tray.ContextMenuStrip = BuildMenu();

        _dash?.Dispose();
        _dash = null;
    }

    private void RestartSensors()
    {
        _sensors.Updated -= OnSensorsUpdated;
        _sensors.Dispose();
        _appliedPollSeconds = _settings.PollSeconds;
        _sensors = new SensorService(_demo, _settings.PollSeconds);
        _sensors.Updated += OnSensorsUpdated;
        _sensors.Start();
        _alerts.Reset();
    }

    private void SetLanguage(string code)
    {
        _settings.Language = code;
        ApplySettings();
    }

    private void SetTheme(string code)
    {
        _settings.Theme = code;
        Theme.Apply(ThemeModeExtensions.Parse(code));
        SettingsStore.Save(_settings);
        UpdateMenuChecks();
    }

    private void ToggleStartup()
    {
        bool enable = !_settings.StartWithWindows;
        bool ok = AutoStart.SetEnabled(enable, msg =>
            MessageBox.Show(msg, Loc.T("tray.startup"), MessageBoxButtons.OK, MessageBoxIcon.Warning));

        if (ok)
        {
            _settings.StartWithWindows = enable;
            SettingsStore.Save(_settings);
        }
        UpdateMenuChecks();
    }

    private void OpenCsvFolder()
    {
        try
        {
            AppPaths.EnsureDir(AppPaths.LogDir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppPaths.LogDir}\"") { UseShellExecute = true });
        }
        catch { }
    }

    private void MakeDiagnostics()
    {
        try
        {
            var path = Probe.Generate();
            MessageBox.Show(
                string.IsNullOrEmpty(path) ? Loc.T("diag.failed") : Loc.T("diag.created", path),
                Loc.T("tray.diagnostics"),
                MessageBoxButtons.OK,
                string.IsNullOrEmpty(path) ? MessageBoxIcon.Error : MessageBoxIcon.Information);
        }
        catch
        {
            MessageBox.Show(Loc.T("diag.failed"), Loc.T("tray.diagnostics"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowAbout()
    {
        MessageBox.Show(
            Loc.T("about.text", AppInfo.Version),
            Loc.T("about.title"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip { ShowImageMargin = false, Font = Fonts.Regular(9.2f) };

        var open = new ToolStripMenuItem(Loc.T("tray.open")) { Font = Fonts.Bold(9.2f) };
        open.Click += (_, _) => TogglePanel();
        menu.Items.Add(open);

        _snoozeItem = new ToolStripMenuItem(Loc.T("tray.snooze"));
        _snoozeItem.Click += (_, _) => ToggleSnooze();
        menu.Items.Add(_snoozeItem);

        menu.Items.Add(new ToolStripSeparator());

        _startupItem = new ToolStripMenuItem(Loc.T("tray.startup"));
        _startupItem.Click += (_, _) => ToggleStartup();
        menu.Items.Add(_startupItem);

        var lang = new ToolStripMenuItem(Loc.T("tray.language"));
        _langTr = new ToolStripMenuItem("Türkçe");
        _langTr.Click += (_, _) => SetLanguage("tr");
        _langEn = new ToolStripMenuItem("English");
        _langEn.Click += (_, _) => SetLanguage("en");
        lang.DropDownItems.Add(_langTr);
        lang.DropDownItems.Add(_langEn);
        menu.Items.Add(lang);

        var theme = new ToolStripMenuItem(Loc.T("tray.theme"));
        _themeItems.Clear();
        void AddTheme(string code, string label)
        {
            var item = new ToolStripMenuItem(label);
            item.Click += (_, _) => SetTheme(code);
            _themeItems[code] = item;
            theme.DropDownItems.Add(item);
        }
        AddTheme("system", Loc.T("theme.system"));
        AddTheme("light", Loc.T("theme.light"));
        AddTheme("dark", Loc.T("theme.dark"));
        menu.Items.Add(theme);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(Loc.T("tray.csv"), null, (_, _) => OpenCsvFolder()));
        menu.Items.Add(new ToolStripMenuItem(Loc.T("tray.diagnostics"), null, (_, _) => MakeDiagnostics()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(Loc.T("tray.about"), null, (_, _) => ShowAbout()));
        menu.Items.Add(new ToolStripMenuItem(Loc.T("tray.quit"), null, (_, _) => Quit()));

        menu.Opening += (_, _) => UpdateMenuChecks();
        UpdateMenuChecks();
        return menu;
    }

    private void UpdateMenuChecks()
    {
        if (_snoozeItem != null)
            _snoozeItem.Text = _settings.IsSnoozed ? Loc.T("tray.unsnooze") : Loc.T("tray.snooze");

        if (_startupItem != null)
            _startupItem.Checked = _settings.StartWithWindows;

        if (_langTr != null) _langTr.Checked = !Loc.IsEnglish;
        if (_langEn != null) _langEn.Checked = Loc.IsEnglish;

        foreach (var (code, item) in _themeItems)
            item.Checked = string.Equals(_settings.Theme, code, StringComparison.OrdinalIgnoreCase);
    }

    private void ShowWizard(SensorSnapshot snapshot)
    {
        using var wizard = new WizardForm(_settings, snapshot);
        _ = wizard.ShowDialog();
        _settings.FirstRunDone = true;
        SettingsStore.Save(_settings);
        ApplySettings();
    }

    private void OnThemeChanged()
    {
        SetIconsForTheme();
    }

    private void Quit()
    {
        _themeTimer.Stop();
        _blink.Stop();
        _tray.Visible = false;
        _tray.Dispose();
        _sensors.Updated -= OnSensorsUpdated;
        _sensors.Dispose();
        _notification?.Dispose();
        _dash?.Dispose();
        _tips?.Dispose();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Theme.Changed -= OnThemeChanged;
            _themeTimer.Dispose();
            _blink.Dispose();
            _sensors.Dispose();
            _tray.Dispose();
        }
        base.Dispose(disposing);
    }
}
