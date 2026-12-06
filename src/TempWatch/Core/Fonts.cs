using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;

namespace TempWatch.Core;

/// <summary>Loads the bundled Google Sans (OFL) fonts and exposes theme-aware fonts.</summary>
public static class Fonts
{
    private static readonly PrivateFontCollection Collection = new();
    private static readonly List<GCHandle> Pinned = new();
    private static bool _loaded;

    public static string Family { get; private set; } = "Segoe UI";

    public static void Load()
    {
        if (_loaded)
            return;
        _loaded = true;

        try
        {
            var asm = Assembly.GetExecutingAssembly();
            foreach (var file in new[] { "GoogleSans-Regular.ttf", "GoogleSans-Bold.ttf" })
            {
                using var stream = asm.GetManifestResourceStream("TempWatch.Assets.fonts." + file);
                if (stream == null)
                    continue;

                var bytes = new byte[stream.Length];
                _ = stream.Read(bytes, 0, bytes.Length);
                var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                Pinned.Add(handle);
                Collection.AddMemoryFont(handle.AddrOfPinnedObject(), bytes.Length);
            }

            var family = Collection.Families.FirstOrDefault();
            if (family != null)
                Family = family.Name;
        }
        catch
        {
            Family = "Segoe UI";
        }
    }

    public static Font Get(float size, FontStyle style = FontStyle.Regular) =>
        new(Family, size, style, GraphicsUnit.Point);

    public static Font Regular(float size) => Get(size, FontStyle.Regular);
    public static Font Bold(float size) => Get(size, FontStyle.Bold);
}
