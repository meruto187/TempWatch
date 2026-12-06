using System.Drawing.Drawing2D;
using TempWatch.Alerts;
using TempWatch.Core;

namespace TempWatch.UI;

public static class TrayIconFactory
{
    public static Icon Create(Tier tier, bool dim = false)
    {
        using var bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var color = dim ? Theme.Muted : Theme.TierColor(tier);

        // thermometer body
        using var brush = new SolidBrush(color);
        using var pen = new Pen(color, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };

        g.DrawLine(pen, 16f, 8.5f, 16f, 18.5f);
        g.FillEllipse(brush, 11.8f, 19.2f, 8.4f, 8.4f);
        g.FillEllipse(brush, 14.2f, 6.2f, 3.6f, 3.6f);

        if (tier == Tier.Danger && !dim)
        {
            using var badge = new SolidBrush(Color.FromArgb(255, 59, 63));
            g.FillEllipse(badge, 20.5f, 2.5f, 9.5f, 9.5f);
            using var font = new Font("Segoe UI", 7.5f, FontStyle.Bold, GraphicsUnit.Pixel);
            TextRenderer.DrawText(g, "!", font, new Rectangle(23, 3, 5, 9), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        return FromBitmap(bmp);
    }

    private static Icon FromBitmap(Bitmap bmp)
    {
        IntPtr handle = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(handle);
            return (Icon)tmp.Clone();
        }
        finally
        {
            Native.DestroyIcon(handle);
        }
    }
}
