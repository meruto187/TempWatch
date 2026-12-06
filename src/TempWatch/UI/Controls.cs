using System.Drawing.Drawing2D;
using TempWatch.Alerts;
using TempWatch.Core;

namespace TempWatch.UI.Controls;

public sealed class PillButton : Button
{
    public Color FillColor { get; set; } = Theme.BtnBg;
    public Color BorderColor { get; set; } = Theme.BtnBorder;
    public Color TextColor { get; set; } = Theme.Text;
    public bool Active { get; set; }
    private bool _hover;

    public PillButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        Font = Fonts.Get(8.6f);
        Cursor = Cursors.Hand;
        Height = 30;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bgBrush = new SolidBrush(BackColor.A == 255 ? BackColor : Theme.Bg))
            g.FillRectangle(bgBrush, ClientRectangle);

        var fill = Active ? Color.FromArgb(38, Theme.TierColor(Tier.Normal)) : FillColor;
        if (_hover)
            fill = ControlPaint.Light(fill, Theme.IsDark ? 0.25f : 0.06f);

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Ui.RoundRect(rect, 8);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
        using var p = new Pen(Active ? Theme.Green : BorderColor, 1f);
        g.DrawPath(p, path);

        var color = Active ? Theme.Green : TextColor;
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

public sealed class TwCheck : Control
{
    private bool _checked;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
                return;
            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke();
        }
    }

    public event Action? CheckedChanged;

    public TwCheck()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 26;
        Font = Fonts.Regular(9.3f);
        Cursor = Cursors.Hand;
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Checked = !Checked;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int box = Ui.Scale(this, 18);
        int top = (Height - box) / 2;
        var rect = new Rectangle(Ui.Scale(this, 1), top, box, box);

        using (var bg = new SolidBrush(Theme.Bg2))
        using (var path = Ui.RoundRect(rect, Ui.Scale(this, 4)))
            g.FillPath(bg, path);

        if (_checked)
        {
            using (var path = Ui.RoundRect(rect, Ui.Scale(this, 4)))
            using (var fill = new SolidBrush(Theme.Green))
                g.FillPath(fill, path);

            using var pen = new Pen(Color.White, Ui.Scale(this, 1.8f))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLines(pen, new[]
            {
                new PointF(rect.Left + box * 0.26f, rect.Top + box * 0.52f),
                new PointF(rect.Left + box * 0.43f, rect.Top + box * 0.69f),
                new PointF(rect.Left + box * 0.75f, rect.Top + box * 0.33f)
            });
        }
        else
        {
            using var border = new Pen(Theme.BtnBorder, 1f);
            using var path = Ui.RoundRect(rect, Ui.Scale(this, 4));
            g.DrawPath(border, path);
        }

        if (!string.IsNullOrEmpty(Text))
        {
            TextRenderer.DrawText(g, Text, Font,
                new Rectangle(rect.Right + Ui.Scale(this, 9), 0, Width - rect.Right - Ui.Scale(this, 9), Height),
                Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                             TextFormatFlags.EndEllipsis);
        }
    }
}

public sealed class SegmentControl : Control
{
    private int _selected;
    private int _hover = -1;

    public string[] Items { get; set; } = Array.Empty<string>();

    public int SelectedIndex
    {
        get => _selected;
        set
        {
            int v = Items.Length == 0 ? 0 : Math.Clamp(value, 0, Items.Length - 1);
            if (_selected == v)
                return;
            _selected = v;
            Invalidate();
            SelectionChanged?.Invoke();
        }
    }

    public event Action? SelectionChanged;

    public SegmentControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 34;
        Font = Fonts.Regular(9f);
        Cursor = Cursors.Hand;
    }

    private int IndexAt(int x)
    {
        if (Items.Length == 0 || Width <= 0)
            return -1;
        int i = x * Items.Length / Width;
        return Math.Clamp(i, 0, Items.Length - 1);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        int i = IndexAt(e.X);
        if (i >= 0)
            SelectedIndex = i;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int i = IndexAt(e.X);
        if (i != _hover)
        {
            _hover = i;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var bg = new SolidBrush(Theme.Bg2))
        using (var path = Ui.RoundRect(outer, Ui.Scale(this, 9)))
            g.FillPath(bg, path);

        int n = Math.Max(1, Items.Length);
        float segW = Width / (float)n;

        for (int i = 0; i < Items.Length; i++)
        {
            var seg = new RectangleF(i * segW + 2, 2, segW - 4, Height - 4);
            bool selected = i == _selected;
            bool hover = i == _hover && !selected;

            using (var path = Ui.RoundRect(seg, Ui.Scale(this, 7)))
            {
                if (selected)
                {
                    using var fill = new SolidBrush(Color.FromArgb(Theme.IsDark ? 46 : 26, Theme.Green));
                    g.FillPath(fill, path);
                    using var pen = new Pen(Theme.Green, 1f);
                    g.DrawPath(pen, path);
                }
                else if (hover)
                {
                    using var fill = new SolidBrush(Color.FromArgb(Theme.IsDark ? 26 : 16, Theme.Text));
                    g.FillPath(fill, path);
                }
            }

            TextRenderer.DrawText(g, Items[i], selected ? Fonts.Get(Font.Size, FontStyle.Bold) : Font,
                new Rectangle((int)seg.Left, (int)seg.Top, (int)seg.Width, (int)seg.Height),
                selected ? Theme.Green : Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                TextFormatFlags.EndEllipsis);
        }
    }
}

public sealed class GlyphButton : Control
{
    public string Glyph { get; set; } = "⚙";
    public Color GlyphColor { get; set; } = Theme.Muted;
    private bool _hover;

    public GlyphButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(26, 26);
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI Symbol", 10.5f);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (_hover)
        {
            using var b = new SolidBrush(Color.FromArgb(Theme.IsDark ? 40 : 22, Theme.Text));
            using var p = Ui.RoundRect(new RectangleF(0, 0, Width, Height), 7);
            e.Graphics.FillPath(b, p);
        }
        TextRenderer.DrawText(e.Graphics, Glyph, Font, ClientRectangle, GlyphColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

public sealed class SensorRowControl : Control
{
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public double? Value { get; set; }
    public Tier Tier { get; set; } = Tier.Normal;
    public double Warn { get; set; } = 80;
    public double Crit { get; set; } = 90;
    public double Min { get; set; } = 30;
    public double Max { get; set; } = 110;

    public SensorRowControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        Height = 62;
        Font = Fonts.Get(9.4f);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int pad = Ui.Scale(this, 14);
        int top = Ui.Scale(this, 9);

        TextRenderer.DrawText(g, Title, Fonts.Bold(9.6f),
            new Rectangle(pad, top, Width - pad * 2 - 90, Ui.Scale(this, 18)),
            Theme.Text, TextFormatFlags.Left | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(g, Subtitle, Fonts.Regular(8.3f),
            new Rectangle(pad, top + Ui.Scale(this, 18), Width - pad * 2 - 90, Ui.Scale(this, 15)),
            Theme.Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        string text = Value.HasValue ? Value.Value.ToString("0") + "°" : "—";
        var valueColor = Value.HasValue ? Theme.TierColor(Tier) : Theme.Muted;
        var vf = Fonts.Bold(16.5f);
        var size = TextRenderer.MeasureText(g, text, vf);
        TextRenderer.DrawText(g, text, vf,
            new Rectangle(Width - pad - size.Width, top - 1, size.Width, Ui.Scale(this, 28)),
            valueColor, TextFormatFlags.Right | TextFormatFlags.NoPadding);

        // progress bar
        int barY = Ui.Scale(this, 45);
        int barH = Ui.Scale(this, 4);
        var trackRect = new RectangleF(pad, barY, Width - pad * 2, barH);
        using (var trackPath = Ui.RoundRect(trackRect, barH / 2f))
        using (var trackBrush = new SolidBrush(Theme.Track))
            g.FillPath(trackBrush, trackPath);

        if (Value.HasValue)
        {
            double pct = Math.Clamp((Value.Value - Min) / (Max - Min), 0, 1);
            float fillW = (float)(trackRect.Width * pct);
            if (fillW > 1)
            {
                var fillRect = new RectangleF(trackRect.X, trackRect.Y, Math.Max(barH, fillW), barH);
                using var fillPath = Ui.RoundRect(fillRect, barH / 2f);
                using var fillBrush = new SolidBrush(Theme.TierColor(Tier));
                g.FillPath(fillBrush, fillPath);
            }
        }
    }
}

public sealed class SparklineControl : Control
{
    private readonly List<float> _values = new();
    private double _warn = 80;
    private double _crit = 90;

    public SparklineControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        Font = Fonts.Get(8f);
    }

    public void SetData(IReadOnlyList<float> values, double warn, double crit)
    {
        _values.Clear();
        _values.AddRange(values);
        _warn = warn;
        _crit = crit;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_values.Count < 2)
            return;

        const double min = 30, max = 110;
        float pad = 2;
        float w = Width - pad * 2;
        float h = Height - pad * 2;

        float Y(double v) => (float)(pad + h - (Math.Clamp(v, min, max) - min) / (max - min) * h);

        const int capacity = 300; // 10 minutes at 2 s polling
        float X(int i) => pad + w * Math.Max(0, capacity - _values.Count + i) / (capacity - 1);

        using var warnPen = new Pen(Color.FromArgb(70, Theme.Amber), 1f) { DashStyle = DashStyle.Dash };
        using var critPen = new Pen(Color.FromArgb(70, Theme.Red), 1f) { DashStyle = DashStyle.Dash };
        g.DrawLine(warnPen, pad, Y(_warn), Width - pad, Y(_warn));
        g.DrawLine(critPen, pad, Y(_crit), Width - pad, Y(_crit));

        var points = new List<PointF>(_values.Count);
        for (int i = 0; i < _values.Count; i++)
            points.Add(new PointF(X(i), Y(_values[i])));

        var area = new GraphicsPath();
        area.AddLines(points.ToArray());
        area.AddLine(points[^1].X, Height - pad, points[0].X, Height - pad);
        area.CloseFigure();

        using (var gradient = new LinearGradientBrush(
                   new Rectangle(0, 0, Width, Height),
                   Color.FromArgb(70, Theme.Amber),
                   Color.FromArgb(0, Theme.Amber),
                   LinearGradientMode.Vertical))
        {
            g.FillPath(gradient, area);
        }

        using var linePen = new Pen(Theme.Amber, 1.8f) { LineJoin = LineJoin.Round };
        g.DrawLines(linePen, points.ToArray());

        var last = points[^1];
        using var dot = new SolidBrush(Theme.Amber);
        g.FillEllipse(dot, last.X - 2.4f, last.Y - 2.4f, 4.8f, 4.8f);
        area.Dispose();
    }
}
