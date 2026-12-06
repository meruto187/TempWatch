using System.Diagnostics;
using System.Drawing.Drawing2D;
using TempWatch.Alerts;
using TempWatch.Core;

namespace TempWatch.UI;

/// <summary>Steam-like toast: slides up from the bottom-right corner, click opens tips.</summary>
public sealed class NotificationForm : Form
{
    private readonly System.Windows.Forms.Timer _animTimer = new() { Interval = 15 };
    private readonly System.Windows.Forms.Timer _fadeTimer = new() { Interval = 15 };
    private readonly System.Windows.Forms.Timer _closeTimer = new() { Interval = 8000 };
    private readonly Stopwatch _watch = new();

    private int _startTop;
    private int _targetTop;
    private bool _closing;
    private string _title = "";
    private string _body = "";
    private Tier _tier = Tier.Warn;

    public event Action? Clicked;

    public NotificationForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);

        _animTimer.Tick += AnimTick;
        _fadeTimer.Tick += FadeTick;
        _closeTimer.Tick += (_, _) => BeginClose();

        MouseEnter += (_, _) => _closeTimer.Stop();
        MouseLeave += (_, _) => { if (Visible) _closeTimer.Start(); };

        Theme.Changed += ApplyTheme;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
            cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
            cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
            return cp;
        }
    }

    public void ShowAlert(string title, string body, Tier tier)
    {
        _title = title;
        _body = body;
        _tier = tier;

        if (!IsHandleCreated)
            CreateHandle();

        if (Visible && !_closing)
        {
            Invalidate();
            _closeTimer.Stop();
            _closeTimer.Start();
            return;
        }

        ApplyTheme();

        var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
        int w = Ui.Scale(this, 380);
        int h = Ui.Scale(this, 104);
        int margin = Ui.Scale(this, 14);

        Width = w;
        Height = h;
        Left = wa.Right - w - margin;
        _targetTop = wa.Bottom - h - margin;
        _startTop = wa.Bottom;

        Top = _startTop;
        Opacity = 0;
        _closing = false;
        Show();

        _watch.Restart();
        _animTimer.Start();
        _closeTimer.Stop();
    }

    private void AnimTick(object? sender, EventArgs e)
    {
        double p = Math.Min(1, _watch.Elapsed.TotalMilliseconds / 260.0);
        double ease = 1 - Math.Pow(1 - p, 3);
        Top = (int)Math.Round(_startTop + (_targetTop - _startTop) * ease);
        Opacity = ease;

        if (p >= 1)
        {
            _animTimer.Stop();
            Opacity = 1;
            if (!_closing)
                _closeTimer.Start();
        }
    }

    private void FadeTick(object? sender, EventArgs e)
    {
        double p = Math.Min(1, _watch.Elapsed.TotalMilliseconds / 150.0);
        Opacity = 1 - p;
        if (p >= 1)
        {
            _fadeTimer.Stop();
            Hide();
            Opacity = 1;
        }
    }

    private void BeginClose()
    {
        if (!Visible || _closing)
            return;
        _closing = true;
        _animTimer.Stop();
        _closeTimer.Stop();
        _watch.Restart();
        _fadeTimer.Start();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (CloseRect.Contains(e.Location))
        {
            BeginClose();
            return;
        }

        try { Clicked?.Invoke(); } catch { }
        BeginClose();
    }

    private Rectangle CloseRect
    {
        get
        {
            int s = Ui.Scale(this, 22);
            return new Rectangle(Width - s - Ui.Scale(this, 10), Ui.Scale(this, 9), s, s);
        }
    }

    public void ApplyTheme()
    {
        BackColor = Theme.Bg;
        Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Ui.ApplyRoundedRegion(this, Ui.Scale(this, 14));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int pad = Ui.Scale(this, 14);
        int radius = Ui.Scale(this, 14);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

        using var path = Ui.RoundRect(rect, radius);
        using (var bg = new SolidBrush(Theme.Bg))
            g.FillPath(bg, path);

        // accent strip
        var accent = Theme.TierColor(_tier);
        g.SetClip(path);
        using (var accentPath = Ui.RoundRect(new RectangleF(0, 0, Ui.Scale(this, 4), Height), 2))
        using (var accentBrush = new SolidBrush(accent))
            g.FillPath(accentBrush, accentPath);
        g.ResetClip();

        using (var borderPath = Ui.RoundRect(rect, radius))
        using (var border = new Pen(Theme.Border, 1f))
            g.DrawPath(border, borderPath);

        // icon
        int iconSize = Ui.Scale(this, 36);
        int iconX = pad + Ui.Scale(this, 4);
        int iconY = Ui.Scale(this, 18);
        var iconRect = new Rectangle(iconX, iconY, iconSize, iconSize);
        using (var iconBg = new SolidBrush(Color.FromArgb(Theme.IsDark ? 46 : 30, accent)))
            g.FillEllipse(iconBg, iconRect);
        using (var iconPen = new Pen(accent, 1.2f))
            g.DrawEllipse(iconPen, iconRect);
        Ui.DrawThermometer(g, new RectangleF(iconX + iconSize * 0.30f, iconY + iconSize * 0.22f,
            iconSize * 0.40f, iconSize * 0.56f), accent, Ui.Scale(this, 1.6f));

        // texts
        int textX = iconX + iconSize + Ui.Scale(this, 12);
        int textW = Width - textX - Ui.Scale(this, 34);
        TextRenderer.DrawText(g, _title, Fonts.Bold(10.4f),
            new Rectangle(textX, Ui.Scale(this, 12), textW, Ui.Scale(this, 20)),
            Theme.Text, TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(g, _body, Fonts.Regular(9.2f),
            new Rectangle(textX, Ui.Scale(this, 33), textW, Ui.Scale(this, 38)),
            Theme.Text, TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);

        TextRenderer.DrawText(g, Loc.T("notif.hint"), Fonts.Regular(8.1f),
            new Rectangle(textX, Ui.Scale(this, 74), textW, Ui.Scale(this, 16)),
            Theme.Muted, TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

        // close
        TextRenderer.DrawText(g, "✕", new Font("Segoe UI Symbol", 9f), CloseRect,
            Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Theme.Changed -= ApplyTheme;
            _animTimer.Dispose();
            _fadeTimer.Dispose();
            _closeTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
