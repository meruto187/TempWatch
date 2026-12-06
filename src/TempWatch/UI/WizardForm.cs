using System.Drawing.Drawing2D;
using TempWatch.Core;
using TempWatch.Sensors;
using TempWatch.UI.Controls;

namespace TempWatch.UI;

/// <summary>Compact first-run wizard: language, sensors, thresholds, autostart.</summary>
public sealed class WizardForm : Form
{
    private readonly AppSettings _settings;
    private readonly List<(RuleSettings rule, TwCheck box)> _sensorBoxes = new();
    private readonly SegmentControl _language = new();
    private readonly SegmentControl _profile = new();
    private readonly TwCheck _startup = new();
    private bool _dragging;
    private Point _drag;

    public WizardForm(AppSettings settings, SensorSnapshot snapshot)
    {
        _settings = settings;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);

        _ = Handle; // final DPI before any Ui.Scale call

        int w = Ui.Scale(this, 560);
        int pad = Ui.Scale(this, 26);
        int y = Ui.Scale(this, 24);

        var title = new Label
        {
            Text = Loc.T("wizard.title"),
            Font = Fonts.Bold(17f),
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            AutoSize = false,
            Bounds = new Rectangle(pad, y, w - pad * 2, Ui.Scale(this, 36))
        };
        y += Ui.Scale(this, 38);

        var subtitle = new Label
        {
            Text = Loc.T("wizard.subtitle"),
            Font = Fonts.Regular(9.6f),
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            AutoSize = false,
            Bounds = new Rectangle(pad, y, w - pad * 2, Ui.Scale(this, 22))
        };
        y += Ui.Scale(this, 44);

        var langLabel = SectionLabel(Loc.T("wizard.language"), pad, y);
        y += Ui.Scale(this, 26);

        _language.Items = new[] { "Türkçe", "English" };
        _language.SelectedIndex = Loc.IsEnglish ? 1 : 0;
        _language.Bounds = new Rectangle(pad, y, Ui.Scale(this, 260), Ui.Scale(this, 34));
        y += Ui.Scale(this, 46);

        var sensorsLabel = SectionLabel(Loc.T("wizard.sensors"), pad, y);
        y += Ui.Scale(this, 28);

        var rules = _settings.Rules.ToList();
        if (rules.Count == 0)
        {
            var none = new Label
            {
                Text = Loc.T("wizard.unavailable"),
                Font = Fonts.Regular(9f),
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(pad, y, w - pad * 2, Ui.Scale(this, 24))
            };
            Controls.Add(none);
            y += Ui.Scale(this, 30);
        }

        foreach (var rule in rules)
        {
            var box = new TwCheck
            {
                Text = Loc.SensorKindName(rule.KindValue) + " — " + rule.Hardware,
                Checked = rule.Enabled,
                Bounds = new Rectangle(pad, y, w - pad * 2, Ui.Scale(this, 26))
            };
            _sensorBoxes.Add((rule, box));
            Controls.Add(box);
            y += Ui.Scale(this, 30);
        }

        y += Ui.Scale(this, 16);
        var profileLabel = SectionLabel(Loc.T("wizard.profile"), pad, y);
        y += Ui.Scale(this, 26);

        _profile.Items = new[]
        {
            Loc.T("wizard.profile.balanced"),
            Loc.T("wizard.profile.cool"),
            Loc.T("wizard.profile.extreme")
        };
        _profile.SelectedIndex = 0;
        _profile.Bounds = new Rectangle(pad, y, w - pad * 2, Ui.Scale(this, 34));
        y += Ui.Scale(this, 46);

        _startup.Text = Loc.T("wizard.startup");
        _startup.Checked = true;
        _startup.Bounds = new Rectangle(pad, y, w - pad * 2, Ui.Scale(this, 26));
        y += Ui.Scale(this, 52);

        int buttonH = Ui.Scale(this, 38);
        var skip = new PillButton
        {
            Text = Loc.T("wizard.skip"),
            FillColor = Theme.BtnBg,
            BorderColor = Theme.BtnBorder,
            TextColor = Theme.Muted,
            Font = Fonts.Get(9f),
            Bounds = new Rectangle(pad, y, Ui.Scale(this, 130), buttonH)
        };
        var start = new PillButton
        {
            Text = Loc.T("wizard.start"),
            FillColor = Theme.Green,
            BorderColor = Theme.Green,
            TextColor = Color.White,
            Font = Fonts.Get(9.2f),
            Bounds = new Rectangle(w - pad - Ui.Scale(this, 150), y, Ui.Scale(this, 150), buttonH)
        };
        skip.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        start.Click += (_, _) => ApplyAndClose();

        Controls.Add(title);
        Controls.Add(subtitle);
        Controls.Add(langLabel);
        Controls.Add(_language);
        Controls.Add(sensorsLabel);
        Controls.Add(profileLabel);
        Controls.Add(_profile);
        Controls.Add(_startup);
        Controls.Add(skip);
        Controls.Add(start);

        Width = w;
        Height = y + buttonH + Ui.Scale(this, 26);

        var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Left = wa.Left + (wa.Width - Width) / 2;
        Top = wa.Top + (wa.Height - Height) / 2;

        MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { _dragging = true; _drag = e.Location; } };
    }

    private Label SectionLabel(string text, int x, int y) => new()
    {
        Text = text,
        Font = Fonts.Bold(9.6f),
        ForeColor = Theme.Text,
        BackColor = Color.Transparent,
        AutoSize = false,
        Bounds = new Rectangle(x, y, Width, Ui.Scale(this, 20))
    };

    private void ApplyAndClose()
    {
        _settings.Language = _language.SelectedIndex == 1 ? "en" : "tr";
        Loc.SetLanguage(_settings.Language);

        string preset = _profile.SelectedIndex switch
        {
            1 => "cool",
            2 => "extreme",
            _ => "balanced"
        };

        foreach (var (rule, box) in _sensorBoxes)
        {
            rule.Enabled = box.Checked;
            if (!box.Checked)
                continue;
            var (warn, crit, danger) = AppSettings.PresetThresholds(rule.KindValue, preset);
            rule.Warn = warn;
            rule.Crit = crit;
            rule.Danger = danger;
        }

        if (_startup.Checked)
        {
            if (AutoStart.SetEnabled(true, _ => { }))
                _settings.StartWithWindows = true;
        }

        SettingsStore.Save(_settings);
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Ui.ApplyRoundedRegion(this, Ui.Scale(this, 16));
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

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Ui.Scale(this, 16));
        using var pen = new Pen(Theme.Border, 1f);
        e.Graphics.DrawPath(pen, path);
    }
}
