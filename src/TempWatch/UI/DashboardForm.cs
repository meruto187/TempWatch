using System.Drawing.Drawing2D;
using TempWatch.Alerts;
using TempWatch.Core;
using TempWatch.Sensors;
using TempWatch.UI.Controls;

namespace TempWatch.UI;

public sealed class DashboardForm : Form
{
    private readonly AppSettings _settings;
    private readonly List<SensorRowControl> _rows = new();
    private readonly SparklineControl _spark = new();
    private readonly Label _fan = new();
    private readonly Label _status = new();
    private readonly GlyphButton _close = new() { Glyph = "✕" };
    private readonly GlyphButton _gear = new() { Glyph = "⚙" };
    private readonly GlyphButton _bulb = new() { Glyph = "?" };
    private readonly PillButton _btnSnooze = new();
    private readonly PillButton _btnCsv = new();
    private readonly PillButton _btnSettings = new();

    private readonly List<string> _rowKeys = new();
    private Tier _tier = Tier.Normal;
    private int _sparkHeaderY;
    private string _sparkInfo = "";
    private bool _suppressHide;
    private bool _dragging;
    private Point _drag;
    private DateTime? _noTempSince;
    private bool _layoutDone;
    public bool PinOpen { get; set; }

    public event Action? SnoozeRequested;
    public event Action? SettingsRequested;
    public event Action? CsvToggleRequested;
    public event Action? TipsRequested;

    public DashboardForm(AppSettings settings)
    {
        _settings = settings;
        _ = Handle; // create the window first so DeviceDpi (and thus Ui.Scale) is final

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);
        Width = Ui.Scale(this, 344);
        Height = Ui.Scale(this, 300);

        _close.Click += (_, _) => Hide();
        _gear.Click += (_, _) => { _suppressHide = true; SettingsRequested?.Invoke(); _suppressHide = false; };
        _bulb.Click += (_, _) => TipsRequested?.Invoke();

        _btnSnooze.Click += (_, _) => SnoozeRequested?.Invoke();
        _btnCsv.Click += (_, _) => CsvToggleRequested?.Invoke();
        _btnSettings.Click += (_, _) => { _suppressHide = true; SettingsRequested?.Invoke(); _suppressHide = false; };

        _fan.AutoSize = false;
        _fan.TextAlign = ContentAlignment.MiddleLeft;
        _fan.ForeColor = Theme.Muted;
        _fan.BackColor = Color.Transparent;
        _fan.Font = Fonts.Regular(8.4f);

        _status.AutoSize = false;
        _status.ForeColor = Theme.Muted;
        _status.BackColor = Color.Transparent;
        _status.Font = Fonts.Regular(9f);
        _status.Visible = false;

        Controls.AddRange(new Control[]
        {
            _spark, _fan, _status, _close, _gear, _bulb, _btnSnooze, _btnCsv, _btnSettings
        });

        Theme.Changed += ApplyTheme;
        ApplyTheme();
        UpdateSnoozeButton();
        LayoutPanel(); // position controls for the pre-first-snapshot state
    }

    public void ShowNearTray()
    {
        var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
        Left = wa.Right - Width - Ui.Scale(this, 12);
        Top = wa.Bottom - Height - Ui.Scale(this, 12);
        Show();
        Activate();
    }

    public void ToggleNearTray()
    {
        if (Visible)
        {
            Hide();
            return;
        }
        ShowNearTray();
    }

    public void UpdateSnapshot(SensorSnapshot snapshot, IReadOnlyList<float> history)
    {
        var temps = snapshot.Temperatures
            .Where(v => v.Value.HasValue)
            .OrderBy(v => KindOrder(v.Info.Kind))
            .ThenByDescending(v => v.Value)
            .Take(4)
            .ToList();

        var keys = temps.Select(t => t.Info.Key).ToList();
        bool changed = !keys.SequenceEqual(_rowKeys);
        if (changed || !_layoutDone)
        {
            RebuildRows(temps);
            _layoutDone = true;
        }

        for (int i = 0; i < _rows.Count && i < temps.Count; i++)
        {
            var t = temps[i];
            var rule = _settings.RuleFor(t.Info.Key);
            _rows[i].Value = t.Value;
            _rows[i].Subtitle = t.Info.Hardware;
            _rows[i].Warn = rule?.Warn ?? 80;
            _rows[i].Crit = rule?.Crit ?? 90;
            _rows[i].Tier = TierFor(t.Value ?? 0, rule);
            _rows[i].Invalidate();
        }

        var overall = temps.Count == 0 ? Tier.Normal : temps.Max(t => TierFor(t.Value ?? 0, _settings.RuleFor(t.Info.Key)));
        if (overall != _tier)
        {
            _tier = overall;
            Invalidate();
        }

        var cpuRule = _settings.Rules.FirstOrDefault(r =>
            temps.Any(t => t.Info.Key == r.Key && t.Info.Kind == SensorKind.Cpu));
        double warn = cpuRule?.Warn ?? 80;
        double crit = cpuRule?.Crit ?? 90;
        _spark.SetData(history, warn, crit);

        if (history.Count > 0)
        {
            double max = history.Max();
            double avg = history.Average();
            _sparkInfo = Loc.T("panel.max", max.ToString("0")) + " · " + Loc.T("panel.avg", avg.ToString("0"));
        }
        else
        {
            _sparkInfo = "";
        }

        var fan = snapshot.Fan;
        _fan.Text = Loc.T("sensor.fan") + "   " +
                    (fan?.Value is float rpm
                        ? rpm.ToString("0") + " RPM"
                        : "—  (" + Loc.T("panel.fanUnavailable") + ")");

        bool noTemps = temps.Count == 0;
        _status.Visible = noTemps;
        if (noTemps)
        {
            _noTempSince ??= DateTime.Now;
            bool gaveUp = snapshot.Elevated && (DateTime.Now - _noTempSince.Value).TotalSeconds >= 10;
            _status.Text = snapshot.Limited
                ? Loc.T("panel.limited")
                : gaveUp ? Loc.T("panel.noTemp") : Loc.T("panel.waiting");
        }
        else
        {
            _noTempSince = null;
        }

        UpdateSnoozeButton();
        _btnCsv.Active = _settings.CsvEnabled;
        _btnCsv.Invalidate();
        Invalidate();
    }

    private static int KindOrder(SensorKind kind) => kind switch
    {
        SensorKind.Cpu => 0,
        SensorKind.Dgpu => 1,
        SensorKind.Igpu => 2,
        _ => 3
    };

    private static Tier TierFor(double value, RuleSettings? rule)
    {
        if (rule != null)
        {
            if (value >= rule.Danger) return Tier.Danger;
            if (value >= rule.Crit) return Tier.Crit;
            if (value >= rule.Warn) return Tier.Warn;
            return Tier.Normal;
        }
        if (value >= 100) return Tier.Danger;
        if (value >= 90) return Tier.Crit;
        if (value >= 80) return Tier.Warn;
        return Tier.Normal;
    }

    private void RebuildRows(IReadOnlyList<SensorValue> temps)
    {
        foreach (var r in _rows)
        {
            Controls.Remove(r);
            r.Dispose();
        }
        _rows.Clear();
        _rowKeys.Clear();

        foreach (var t in temps)
        {
            var rule = _settings.RuleFor(t.Info.Key);
            var row = new SensorRowControl
            {
                Title = Loc.SensorKindName(t.Info.Kind),
                Subtitle = t.Info.Hardware,
                Value = t.Value,
                Warn = rule?.Warn ?? 80,
                Crit = rule?.Crit ?? 90,
                Tier = TierFor(t.Value ?? 0, rule),
                Width = Width
            };
            row.SensorRowControl_Scale();
            Controls.Add(row);
            _rows.Add(row);
            _rowKeys.Add(t.Info.Key);
        }

        LayoutPanel();
    }

    private void LayoutPanel()
    {
        int pad = Ui.Scale(this, 14);
        int y = Ui.Scale(this, 50);

        foreach (var row in _rows)
        {
            row.Bounds = new Rectangle(0, y, Width, Ui.Scale(this, 62));
            y += Ui.Scale(this, 62);
        }

        bool hasRows = _rows.Count > 0;
        _spark.Visible = hasRows;

        int fanY;
        if (hasRows)
        {
            _sparkHeaderY = y + Ui.Scale(this, 4);
            _spark.Bounds = new Rectangle(pad, _sparkHeaderY + Ui.Scale(this, 22),
                Width - pad * 2, Ui.Scale(this, 66));
            fanY = _spark.Bottom + Ui.Scale(this, 4);
        }
        else
        {
            // No sensors: show the explanation in the body and skip the empty
            // sparkline, so the card stays compact instead of showing a void.
            _status.Bounds = new Rectangle(pad, y + Ui.Scale(this, 4),
                Width - pad * 2, Ui.Scale(this, 60));
            _sparkHeaderY = 0;
            fanY = _status.Bottom + Ui.Scale(this, 12);
        }

        _fan.Bounds = new Rectangle(pad, fanY, Width - pad * 2, Ui.Scale(this, 20));

        int footerY = fanY + Ui.Scale(this, 26);
        int buttonH = Ui.Scale(this, 32);
        int gap = Ui.Scale(this, 8);
        int csvW = Ui.Scale(this, 66);
        int settingsW = Ui.Scale(this, 96);
        int snoozeW = Width - pad * 2 - csvW - settingsW - gap * 2;

        _btnSnooze.Bounds = new Rectangle(pad, footerY, snoozeW, buttonH);
        _btnCsv.Bounds = new Rectangle(pad + snoozeW + gap, footerY, csvW, buttonH);
        _btnSettings.Bounds = new Rectangle(Width - pad - settingsW, footerY, settingsW, buttonH);
        _btnSnooze.Font = Fonts.Get(8.5f);
        _btnCsv.Font = Fonts.Get(8.5f);
        _btnSettings.Font = Fonts.Get(8.5f);

        int newHeight = footerY + buttonH + Ui.Scale(this, 12);
        if (Height != newHeight)
            Height = newHeight;

        _close.Location = new Point(Width - Ui.Scale(this, 36), Ui.Scale(this, 10));
        _gear.Location = new Point(_close.Left - Ui.Scale(this, 30), Ui.Scale(this, 10));
        _bulb.Location = new Point(_gear.Left - Ui.Scale(this, 30), Ui.Scale(this, 10));

        Ui.ApplyRoundedRegion(this, Ui.Scale(this, 14));
    }

    public void SetCsvState(bool enabled)
    {
        _btnCsv.Active = enabled;
        _btnCsv.Invalidate();
    }

    public void SetSnoozed(bool snoozed)
    {
        _btnSnooze.Text = snoozed ? Loc.T("tray.unsnooze") : Loc.T("panel.snooze");
        _btnSnooze.Active = snoozed;
        _btnSnooze.Invalidate();
    }

    private void UpdateSnoozeButton() => SetSnoozed(_settings.IsSnoozed);

    public void ApplyTheme()
    {
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        _fan.ForeColor = Theme.Muted;
        _status.ForeColor = Theme.Muted;

        _btnSnooze.Text = Loc.T("panel.snooze");
        _btnSnooze.FillColor = Theme.BtnBg;
        _btnSnooze.BorderColor = Theme.BtnBorder;
        _btnSnooze.TextColor = Theme.Text;

        _btnCsv.Text = Loc.T("panel.csv");
        _btnCsv.FillColor = Theme.BtnBg;
        _btnCsv.BorderColor = Theme.BtnBorder;
        _btnCsv.TextColor = Theme.Text;
        _btnCsv.Active = _settings.CsvEnabled;

        _btnSettings.Text = Loc.T("panel.settings");
        _btnSettings.FillColor = Theme.BtnBg;
        _btnSettings.BorderColor = Theme.BtnBorder;
        _btnSettings.TextColor = Theme.Text;

        _close.GlyphColor = Theme.Muted;
        _gear.GlyphColor = Theme.Muted;
        _bulb.GlyphColor = Theme.Muted;

        foreach (var row in _rows)
            row.Invalidate();

        Ui.ApplyRoundedRegion(this, Ui.Scale(this, 14));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = Ui.RoundRect(rect, Ui.Scale(this, 14)))
        using (var bg = new SolidBrush(Theme.Bg))
            g.FillPath(bg, path);

        using (var path = Ui.RoundRect(rect, Ui.Scale(this, 14)))
        using (var pen = new Pen(Theme.Border, 1f))
            g.DrawPath(pen, path);

        // header icon
        Ui.DrawThermometer(g, new RectangleF(Ui.Scale(this, 16), Ui.Scale(this, 13),
            Ui.Scale(this, 18), Ui.Scale(this, 22)), Theme.TierColor(_tier), Ui.Scale(this, 1.4f));

        var nameFont = Fonts.Bold(10.4f);
        TextRenderer.DrawText(g, "TempWatch", nameFont,
            new Rectangle(Ui.Scale(this, 42), Ui.Scale(this, 12), Ui.Scale(this, 100), Ui.Scale(this, 22)),
            Theme.Text, TextFormatFlags.Left | TextFormatFlags.NoPrefix);

        int nameW = TextRenderer.MeasureText(g, "TempWatch", nameFont).Width;
        var chipRect = new Rectangle(Ui.Scale(this, 42) + nameW + Ui.Scale(this, 7), Ui.Scale(this, 15),
            Ui.Scale(this, 38), Ui.Scale(this, 16));
        using (var chip = new SolidBrush(Color.FromArgb(Theme.IsDark ? 30 : 18, Theme.Text)))
        using (var chipPath = Ui.RoundRect(chipRect, Ui.Scale(this, 4)))
            g.FillPath(chip, chipPath);
        TextRenderer.DrawText(g, AppInfo.Version, Fonts.Regular(7.2f), chipRect, Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using (var divider = new Pen(Theme.Border, 1f))
            g.DrawLine(divider, Ui.Scale(this, 14), Ui.Scale(this, 46),
                Width - Ui.Scale(this, 14), Ui.Scale(this, 46));

        // sparkline header
        if (_spark.Visible)
        {
            TextRenderer.DrawText(g, Loc.T("panel.last10"), Fonts.Regular(8.1f),
                new Rectangle(Ui.Scale(this, 16), _sparkHeaderY, Ui.Scale(this, 120), Ui.Scale(this, 18)),
                Theme.Muted, TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, _sparkInfo, Fonts.Regular(8.1f),
                new Rectangle(Width - Ui.Scale(this, 210), _sparkHeaderY, Ui.Scale(this, 194), Ui.Scale(this, 18)),
                Theme.Muted, TextFormatFlags.Right | TextFormatFlags.NoPrefix);
        }
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (!_suppressHide && !PinOpen)
            Hide();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Ui.ApplyRoundedRegion(this, Ui.Scale(this, 14));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && e.Y < Ui.Scale(this, 46))
        {
            _dragging = true;
            _drag = e.Location;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            Left += e.X - _drag.X;
            Top += e.Y - _drag.Y;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Theme.Changed -= ApplyTheme;
        base.Dispose(disposing);
    }
}

internal static class SensorRowExtensions
{
    public static void SensorRowControl_Scale(this SensorRowControl row)
    {
        // rows are laid out explicitly; keeps the call site readable
    }
}
