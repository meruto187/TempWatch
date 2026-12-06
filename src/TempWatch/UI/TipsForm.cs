using System.Drawing.Drawing2D;
using TempWatch.Alerts;
using TempWatch.Core;
using TempWatch.UI.Controls;

namespace TempWatch.UI;

public sealed class TipsForm : Form
{
    private readonly Action _onSnooze;

    public TipsForm(string sensorLabel, double? temp, Tier tier, Action onSnooze)
    {
        _onSnooze = onSnooze;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);
        Theme.Changed += ApplyTheme;

        _ = Handle; // final DPI before any Ui.Scale call

        int w = Ui.Scale(this, 430);
        int pad = Ui.Scale(this, 20);
        int inner = w - pad * 2;

        var title = new Label
        {
            Text = Loc.T("tips.title"),
            Font = Fonts.Bold(13f),
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            AutoSize = false,
            Bounds = new Rectangle(pad, Ui.Scale(this, 18), inner, Ui.Scale(this, 30))
        };

        var subtitle = new Label
        {
            Text = sensorLabel + " " + Loc.FormatTemp(temp) + "C",
            Font = Fonts.Regular(9.4f),
            ForeColor = Theme.TierColor(tier),
            BackColor = Color.Transparent,
            AutoSize = false,
            Bounds = new Rectangle(pad, Ui.Scale(this, 48), inner, Ui.Scale(this, 22))
        };

        var tipFont = Fonts.Regular(9.3f);
        int y = Ui.Scale(this, 78);

        if (tier == Tier.Danger)
        {
            var danger = CreateTip(Loc.T("tips.danger"), tipFont, Theme.Red, pad, y, inner);
            Controls.Add(danger);
            y = danger.Bottom + Ui.Scale(this, 6);
        }

        for (int i = 1; i <= 6; i++)
        {
            var tip = CreateTip(Loc.T("tips." + i), tipFont, Theme.Text, pad, y, inner);
            Controls.Add(tip);
            y = tip.Bottom + Ui.Scale(this, 4);
        }

        int buttonY = y + Ui.Scale(this, 10);
        int buttonH = Ui.Scale(this, 34);
        int gap = Ui.Scale(this, 10);
        int okW = Ui.Scale(this, 120);
        int snoozeW = Ui.Scale(this, 140);

        var snooze = new PillButton
        {
            Text = Loc.T("tips.snooze"),
            FillColor = Theme.BtnBg,
            BorderColor = Theme.BtnBorder,
            TextColor = Theme.Text,
            Font = Fonts.Get(9f),
            Bounds = new Rectangle(w - pad - okW - gap - snoozeW, buttonY, snoozeW, buttonH)
        };
        snooze.Click += (_, _) => { _onSnooze(); Close(); };

        var ok = new PillButton
        {
            Text = Loc.T("tips.ok"),
            FillColor = Theme.Green,
            BorderColor = Theme.Green,
            TextColor = Color.White,
            Font = Fonts.Get(9f),
            Bounds = new Rectangle(w - pad - okW, buttonY, okW, buttonH)
        };
        ok.Click += (_, _) => Close();

        Controls.Add(snooze);
        Controls.Add(ok);
        Controls.Add(title);
        Controls.Add(subtitle);

        Width = w;
        Height = buttonY + buttonH + pad + Ui.Scale(this, 8);

        var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
        Left = wa.Right - Width - Ui.Scale(this, 16);
        Top = wa.Bottom - Height - Ui.Scale(this, 16);
        if (Left < wa.Left + 8) Left = wa.Left + 8;
        if (Top < wa.Top + 8) Top = wa.Top + 8;

        MouseDown += (_, e) => DragMove(e);
    }

    private static Label CreateTip(string text, Font font, Color color, int x, int y, int width)
    {
        var size = TextRenderer.MeasureText("•   " + text, font,
            new Size(width, 0), TextFormatFlags.WordBreak);
        return new Label
        {
            Text = "•   " + text,
            Font = font,
            ForeColor = color,
            BackColor = Color.Transparent,
            AutoSize = false,
            Bounds = new Rectangle(x, y, width, Math.Max(size.Height, 20))
        };
    }

    protected override bool ShowWithoutActivation => false;

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Ui.ApplyRoundedRegion(this, Ui.Scale(this, 16));
    }

    private Point _drag;
    private bool _dragging;

    private void DragMove(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;
        _dragging = true;
        _drag = e.Location;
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

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Close();
    }

    public void ApplyTheme()
    {
        BackColor = Theme.Bg;
        foreach (Control c in Controls)
        {
            if (c is Label l && l.Font.Bold)
                l.ForeColor = Theme.Text;
            else if (c is Label ll && ll.ForeColor != Theme.Red)
                ll.ForeColor = Theme.Text;
            else if (c is PillButton b)
            {
                b.FillColor = Theme.BtnBg;
                b.BorderColor = Theme.BtnBorder;
                b.TextColor = Theme.Text;
                b.Invalidate();
            }
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Ui.Scale(this, 16));
        using var pen = new Pen(Theme.Border, 1f);
        g.DrawPath(pen, path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Theme.Changed -= ApplyTheme;
        base.Dispose(disposing);
    }
}
