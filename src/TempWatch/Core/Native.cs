using System.Runtime.InteropServices;

namespace TempWatch.Core;

public static class Native
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool DestroyIcon(IntPtr hIcon);

    public static void UseImmersiveDarkMode(IntPtr handle, bool dark)
    {
        if (handle == IntPtr.Zero)
            return;
        try
        {
            int value = dark ? 1 : 0;
            _ = DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
        }
        catch { }
    }

    public static void UseRoundedCorners(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
            return;
        try
        {
            int value = DWMWCP_ROUND;
            _ = DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref value, sizeof(int));
        }
        catch { }
    }
}
