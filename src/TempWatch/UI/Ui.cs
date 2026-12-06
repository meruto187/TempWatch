using System.Drawing.Drawing2D;

namespace TempWatch.UI;

public static class Ui
{
    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        if (d <= 0)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void ApplyRoundedRegion(Control control, int radius)
    {
        if (control.Width <= 0 || control.Height <= 0)
            return;
        using var path = RoundRect(new Rectangle(0, 0, control.Width, control.Height), radius);
        var old = control.Region;
        control.Region = new Region(path);
        old?.Dispose();
    }

    public static int Scale(Control control, int value) =>
        (int)Math.Round(value * control.DeviceDpi / 96.0);

    public static float Scale(Control control, float value) =>
        (float)(value * control.DeviceDpi / 96.0);

    public static void DrawThermometer(Graphics g, RectangleF rect, Color color, float stroke)
    {
        using var pen = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float cx = rect.X + rect.Width / 2f;
        float top = rect.Y + stroke * 1.6f;
        float bulbR = rect.Width * 0.26f;
        float bulbY = rect.Bottom - bulbR - stroke;
        float tubeTop = top + rect.Width * 0.16f;

        g.DrawLine(pen, cx, tubeTop, cx, bulbY - bulbR * 0.6f);
        g.FillEllipse(new SolidBrush(color), cx - bulbR, bulbY - bulbR, bulbR * 2, bulbR * 2);
        // small cap
        using var capBrush = new SolidBrush(color);
        g.FillEllipse(capBrush, cx - stroke * 1.05f, top, stroke * 2.1f, stroke * 2.1f);
    }
}
