using TempWatch.Core;
using TempWatch.UI.Controls;

namespace TempWatch.UI;

public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;
    private readonly TwCheck _startup = new();
    private readonly TwCheck _csv = new();
    private readonly TwCheck _sound = new();
    private readonly TrackBar _volume = new();
    private readonly NumericUpDown _interval = new();
    private readonly SegmentControl _theme = new();
    private readonly SegmentControl _language = new();

    private readonly List<(RuleSettings rule, TwCheck enabled, NumericUpDown warn, NumericUpDown crit, NumericUpDown danger)> _ruleRows = new();

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;

        Text = Loc.T("settings.title");
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        _ = Handle; // final DPI before any Ui.Scale call
        ClientSize = new Size(Ui.Scale(this, 560), Ui.Scale(this, 700));
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Fonts.Regular(9.4f);

        BuildUi();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.UseImmersiveDarkMode(Handle, Theme.IsDark);
    }

    private void BuildUi()
    {
        int rowWidth = Ui.Scale(this, 500);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(Ui.Scale(this, 20), Ui.Scale(this, 8), Ui.Scale(this, 20), Ui.Scale(this, 6)),
            BackColor = Theme.Bg
        };

        flow.Controls.Add(Section(Loc.T("settings.general")));

        _startup.Text = Loc.T("settings.startup");
        _startup.Checked = _settings.StartWithWindows;
        flow.Controls.Add(CheckRow(_startup, rowWidth));

        _csv.Text = Loc.T("settings.csv");
        _csv.Checked = _settings.CsvEnabled;
        flow.Controls.Add(CheckRow(_csv, rowWidth));

        _sound.Text = Loc.T("settings.sound");
        _sound.Checked = _settings.SoundEnabled;
        flow.Controls.Add(CheckRow(_sound, rowWidth));

        _volume.Minimum = 0;
        _volume.Maximum = 100;
        _volume.TickFrequency = 10;
        _volume.Value = (int)Math.Round(_settings.Volume * 100);
        _volume.Width = Ui.Scale(this, 260);
        flow.Controls.Add(LabelRow(Loc.T("settings.volume"), _volume, rowWidth));

        _interval.Minimum = 1;
        _interval.Maximum = 10;
        _interval.Value = Math.Clamp(_settings.PollSeconds, 1, 10);
        _interval.Width = Ui.Scale(this, 80);
        flow.Controls.Add(LabelRow(Loc.T("settings.interval"), _interval, rowWidth));

        _theme.Items = new[] { Loc.T("theme.system"), Loc.T("theme.light"), Loc.T("theme.dark") };
        _theme.SelectedIndex = ThemeModeExtensions.Parse(_settings.Theme) switch
        {
            ThemeMode.Light => 1,
            ThemeMode.Dark => 2,
            _ => 0
        };
        _theme.Width = Ui.Scale(this, 250);
        flow.Controls.Add(LabelRow(Loc.T("settings.theme"), _theme, rowWidth));

        _language.Items = new[] { "Türkçe", "English" };
        _language.SelectedIndex = Loc.IsEnglish ? 1 : 0;
        _language.Width = Ui.Scale(this, 250);
        flow.Controls.Add(LabelRow(Loc.T("settings.language"), _language, rowWidth));

        flow.Controls.Add(Section(Loc.T("settings.alerts")));

        var header = new Panel
        {
            Width = rowWidth,
            Height = Ui.Scale(this, 22),
            Margin = new Padding(0, 0, 0, 2),
            BackColor = Color.Transparent
        };
        AddCaption(header, Loc.T("settings.enabled"), 24, 0, 200, TextFormatFlags.Left);
        AddCaption(header, Loc.T("settings.warn"), 300, 0, 60, TextFormatFlags.HorizontalCenter);
        AddCaption(header, Loc.T("settings.crit"), 370, 0, 60, TextFormatFlags.HorizontalCenter);
        AddCaption(header, Loc.T("settings.danger"), 440, 0, 60, TextFormatFlags.HorizontalCenter);
        flow.Controls.Add(header);

        foreach (var rule in _settings.Rules)
            flow.Controls.Add(RuleRow(rule, rowWidth));

        if (_settings.Rules.Count == 0)
        {
            flow.Controls.Add(new Label
            {
                Text = Loc.T("panel.waiting"),
                AutoSize = true,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                Margin = new Padding(0, Ui.Scale(this, 6), 0, Ui.Scale(this, 6))
            });
        }

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = Ui.Scale(this, 60),
            Width = ClientSize.Width,
            BackColor = Theme.Bg
        };

        int buttonH = Ui.Scale(this, 34);
        int saveW = Ui.Scale(this, 110);
        int cancelW = Ui.Scale(this, 100);
        int gap = Ui.Scale(this, 10);
        int rightPad = Ui.Scale(this, 20);

        var save = new PillButton
        {
            Text = Loc.T("settings.save"),
            FillColor = Theme.Green,
            BorderColor = Theme.Green,
            TextColor = Color.White,
            Font = Fonts.Get(9f),
            Size = new Size(saveW, buttonH),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(ClientSize.Width - rightPad - saveW, Ui.Scale(this, 13))
        };

        var cancel = new PillButton
        {
            Text = Loc.T("settings.cancel"),
            FillColor = Theme.BtnBg,
            BorderColor = Theme.BtnBorder,
            TextColor = Theme.Text,
            Font = Fonts.Get(9f),
            Size = new Size(cancelW, buttonH),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(save.Left - gap - cancelW, Ui.Scale(this, 13))
        };

        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        save.Click += (_, _) => SaveAndClose();

        footer.Controls.Add(cancel);
        footer.Controls.Add(save);

        // Add the Fill panel first, then the docked-bottom footer. The footer is
        // docked before the Fill panel (reverse z-order), so the flow panel fills
        // only the remaining space and never overlaps the buttons.
        Controls.Add(flow);
        Controls.Add(footer);
    }

    private Panel Section(string text)
    {
        var panel = new Panel
        {
            Width = Ui.Scale(this, 500),
            Height = Ui.Scale(this, 36),
            Margin = new Padding(0, Ui.Scale(this, 12), 0, 0),
            BackColor = Color.Transparent
        };
        panel.Controls.Add(new Label
        {
            Text = text,
            Font = Fonts.Bold(10.6f),
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            AutoSize = false,
            Bounds = new Rectangle(0, Ui.Scale(this, 12), Ui.Scale(this, 400), Ui.Scale(this, 22))
        });
        return panel;
    }

    private void AddCaption(Control parent, string text, int x, int y, int width, TextFormatFlags align)
    {
        parent.Controls.Add(new Label
        {
            Text = text,
            Font = Fonts.Regular(8.1f),
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            AutoSize = false,
            TextAlign = align == TextFormatFlags.HorizontalCenter ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft,
            Bounds = new Rectangle(Ui.Scale(this, x), Ui.Scale(this, y), Ui.Scale(this, width), Ui.Scale(this, 20))
        });
    }

    private Panel CheckRow(Control control, int width)
    {
        control.BackColor = Color.Transparent;
        control.Bounds = new Rectangle(Ui.Scale(this, 14), Ui.Scale(this, 1), width - Ui.Scale(this, 20), Ui.Scale(this, 26));

        return new Panel
        {
            Width = width,
            Height = Ui.Scale(this, 29),
            Margin = new Padding(0, 0, 0, 1),
            BackColor = Color.Transparent,
            Controls = { control }
        };
    }

    private Panel LabelRow(string label, Control control, int width)
    {
        var panel = new Panel
        {
            Width = width,
            Height = Ui.Scale(this, 38),
            Margin = new Padding(0, 0, 0, 2),
            BackColor = Color.Transparent
        };

        panel.Controls.Add(new Label
        {
            Text = label,
            Font = Fonts.Regular(9.3f),
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            AutoSize = false,
            Bounds = new Rectangle(Ui.Scale(this, 2), Ui.Scale(this, 9), Ui.Scale(this, 250), Ui.Scale(this, 22))
        });

        control.Location = new Point(Ui.Scale(this, 270), Ui.Scale(this, 2));
        control.BackColor = Theme.Bg2;
        control.ForeColor = Theme.Text;
        panel.Controls.Add(control);
        return panel;
    }

    private Panel RuleRow(RuleSettings rule, int width)
    {
        var panel = new Panel
        {
            Width = width,
            Height = Ui.Scale(this, 34),
            Margin = new Padding(0, 0, 0, 3),
            BackColor = Color.Transparent
        };

        var enabled = new TwCheck
        {
            Checked = rule.Enabled,
            Bounds = new Rectangle(Ui.Scale(this, 2), Ui.Scale(this, 4), Ui.Scale(this, 22), Ui.Scale(this, 24))
        };

        var label = new Label
        {
            Text = Loc.SensorKindName(rule.KindValue),
            Font = Fonts.Regular(9.2f),
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            AutoSize = false,
            Bounds = new Rectangle(Ui.Scale(this, 26), Ui.Scale(this, 7), Ui.Scale(this, 260), Ui.Scale(this, 22))
        };

        NumericUpDown Num(double value, int x)
        {
            var num = new NumericUpDown
            {
                Minimum = 30,
                Maximum = 120,
                DecimalPlaces = 0,
                Value = (decimal)Math.Clamp(value, 30, 120),
                Width = Ui.Scale(this, 60),
                Location = new Point(Ui.Scale(this, x), Ui.Scale(this, 4)),
                BackColor = Theme.Bg2,
                ForeColor = Theme.Text,
                BorderStyle = BorderStyle.FixedSingle
            };
            num.Font = Fonts.Regular(9f);
            return num;
        }

        var warn = Num(rule.Warn, 300);
        var crit = Num(rule.Crit, 370);
        var danger = Num(rule.Danger, 440);

        panel.Controls.Add(enabled);
        panel.Controls.Add(label);
        panel.Controls.Add(warn);
        panel.Controls.Add(crit);
        panel.Controls.Add(danger);

        _ruleRows.Add((rule, enabled, warn, crit, danger));
        return panel;
    }

    private void SaveAndClose()
    {
        foreach (var (rule, enabled, warn, crit, danger) in _ruleRows)
        {
            double w = (double)warn.Value, c = (double)crit.Value, d = (double)danger.Value;
            if (!(w < c && c < d))
            {
                MessageBox.Show(this,
                    Loc.IsEnglish
                        ? "Thresholds must increase: warning < critical < danger."
                        : "Eşikler artan olmalı: uyarı < kritik < tehlike.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        _settings.CsvEnabled = _csv.Checked;
        _settings.SoundEnabled = _sound.Checked;
        _settings.Volume = _volume.Value / 100.0;
        _settings.PollSeconds = (int)_interval.Value;
        _settings.Theme = new[] { "system", "light", "dark" }[Math.Max(0, _theme.SelectedIndex)];
        _settings.Language = _language.SelectedIndex == 1 ? "en" : "tr";

        foreach (var (rule, enabled, warn, crit, danger) in _ruleRows)
        {
            rule.Enabled = enabled.Checked;
            rule.Warn = (double)warn.Value;
            rule.Crit = (double)crit.Value;
            rule.Danger = (double)danger.Value;
        }

        if (_startup.Checked != _settings.StartWithWindows)
        {
            bool ok = AutoStart.SetEnabled(_startup.Checked, msg =>
            {
                MessageBox.Show(this, msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            });
            if (ok)
                _settings.StartWithWindows = _startup.Checked;
            else
                _startup.Checked = _settings.StartWithWindows;
        }

        SettingsStore.Save(_settings);
        DialogResult = DialogResult.OK;
        Close();
    }
}
