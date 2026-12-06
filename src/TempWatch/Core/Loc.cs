using System.Globalization;
using TempWatch.Sensors;

namespace TempWatch.Core;

public static class Loc
{
    public enum Lang { Tr, En }

    public static Lang Language { get; private set; } = Lang.Tr;

    public static void SetLanguage(string code)
    {
        Language = string.Equals(code, "en", StringComparison.OrdinalIgnoreCase) ? Lang.En : Lang.Tr;
        var ci = Language == Lang.En
            ? CultureInfo.GetCultureInfo("en-US")
            : CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = ci;
        CultureInfo.DefaultThreadCurrentUICulture = ci;
    }

    public static bool IsEnglish => Language == Lang.En;

    public static string T(string key)
    {
        if (Strings.TryGetValue(key, out var pair))
            return Language == Lang.En ? pair.en : pair.tr;
        return key;
    }

    public static string T(string key, params object[] args)
    {
        try
        {
            var text = T(key);
            for (int i = args.Length; i >= 1; i--)
                text = text.Replace("%" + i.ToString(CultureInfo.InvariantCulture),
                    "{" + (i - 1).ToString(CultureInfo.InvariantCulture) + "}");
            return string.Format(CultureInfo.CurrentCulture, text, args);
        }
        catch { return T(key); }
    }

    public static string SensorKindName(SensorKind kind) => kind switch
    {
        SensorKind.Cpu => T("sensor.cpu"),
        SensorKind.Dgpu => T("sensor.dgpu"),
        SensorKind.Igpu => T("sensor.igpu"),
        SensorKind.Gpu => T("sensor.gpu"),
        SensorKind.Fan => T("sensor.fan"),
        _ => T("sensor.gpu")
    };

    public static string FormatTemp(double? value) =>
        value.HasValue ? value.Value.ToString("0", CultureInfo.CurrentCulture) + "°" : "—";

    private static readonly Dictionary<string, (string tr, string en)> Strings = new()
    {
        // generic
        ["app.name"] = ("TempWatch", "TempWatch"),
        ["unit.c"] = ("°C", "°C"),

        // tray menu
        ["tray.open"] = ("Paneli aç", "Open panel"),
        ["tray.snooze"] = ("Uyarıları 10 dk sustur", "Snooze alerts for 10 min"),
        ["tray.unsnooze"] = ("Susturmayı bitir", "Resume alerts"),
        ["tray.startup"] = ("Windows ile başlat", "Start with Windows"),
        ["tray.language"] = ("Dil", "Language"),
        ["tray.theme"] = ("Tema", "Theme"),
        ["theme.system"] = ("Sistem", "System"),
        ["theme.light"] = ("Açık", "Light"),
        ["theme.dark"] = ("Koyu", "Dark"),
        ["tray.csv"] = ("CSV klasörünü aç", "Open CSV folder"),
        ["tray.diagnostics"] = ("Tanılama dosyası oluştur", "Create diagnostics file"),
        ["tray.about"] = ("Hakkında", "About"),
        ["tray.quit"] = ("Çıkış", "Exit"),
        ["tray.snoozedUntil"] = ("Uyarılar %1'e kadar susturuldu", "Alerts snoozed until %1"),

        // sensors
        ["sensor.cpu"] = ("CPU", "CPU"),
        ["sensor.dgpu"] = ("Ayrık GPU", "Discrete GPU"),
        ["sensor.igpu"] = ("iGPU", "iGPU"),
        ["sensor.gpu"] = ("GPU", "GPU"),
        ["sensor.fan"] = ("Fan", "Fan"),

        // notifications
        ["notif.warn.title"] = ("%1 sıcaklığı yükseliyor", "%1 temperature is rising"),
        ["notif.crit.title"] = ("%1 sıcaklığı kritik seviyede", "%1 temperature is critical"),
        ["notif.danger.title"] = ("Tehlike: %1°C aşıldı", "Danger: above %1°C"),
        ["notif.danger.sustained"] = ("Hâlâ %1°C üzerinde", "Still above %1°C"),
        ["notif.hint"] = ("Ayrıntılar ve öneriler için tıkla", "Click for details and tips"),

        // dashboard
        ["panel.last10"] = ("Son 10 dk", "Last 10 min"),
        ["panel.max"] = ("maks %1°", "max %1°"),
        ["panel.avg"] = ("ort %1°", "avg %1°"),
        ["panel.fanUnavailable"] = ("bu modelde okunamıyor", "not available on this model"),
        ["panel.snooze"] = ("Sustur", "Snooze"),
        ["panel.csv"] = ("CSV", "CSV"),
        ["panel.settings"] = ("Ayarlar", "Settings"),
        ["panel.tips"] = ("Öneriler", "Tips"),
        ["panel.limited"] = ("Yönetici izni yok — CPU sensörleri kapalı", "No admin rights — CPU sensors unavailable"),
        ["panel.waiting"] = ("Sensörler okunuyor…", "Reading sensors…"),
        ["panel.noTemp"] = ("Bu cihazda sıcaklık sensörü okunamıyor. Bazı yeni Intel modelleri desteklenmiyor olabilir.",
                            "No temperature sensor could be read on this device. Some newer Intel models may be unsupported."),

        // tips
        ["tips.title"] = ("Sıcaklığı düşürmek için", "To cool things down"),
        ["tips.1"] = ("Arka planda çalışan ağır uygulamaları ve oyunları kapat.", "Close heavy background apps and games."),
        ["tips.2"] = ("Laptopu sert ve düz bir zemine koy; alt hava deliklerini kapatma.", "Put the laptop on a hard, flat surface; don't block the vents."),
        ["tips.3"] = ("Fan çıkışlarını ve delikleri temizle, gerekirse basınçlı hava kullan.", "Clean the fan exhausts and vents, use compressed air if needed."),
        ["tips.4"] = ("Oyun içi grafik ayarlarını düşür veya FPS'i sınırla.", "Lower in-game graphics settings or cap the FPS."),
        ["tips.5"] = ("Güç planını Dengeli'ye al; yüksek performans daha çok ısı üretir.", "Switch the power plan to Balanced; high performance runs hotter."),
        ["tips.6"] = ("Soğutucu ped kullan veya laptopu biraz yükselterek hava akışını artır.", "Use a cooling pad or raise the laptop for better airflow."),
        ["tips.danger"] = ("Bilgisayarı kapatıp birkaç dakika dinlendir.", "Shut it down and let it cool for a few minutes."),
        ["tips.ok"] = ("Anladım", "Got it"),
        ["tips.snooze"] = ("10 dk sustur", "Snooze 10 min"),

        // settings
        ["settings.title"] = ("Ayarlar", "Settings"),
        ["settings.general"] = ("Genel", "General"),
        ["settings.alerts"] = ("Uyarı eşikleri", "Alert thresholds"),
        ["settings.sound"] = ("Uyarı sesi", "Alert sound"),
        ["settings.volume"] = ("Ses düzeyi", "Volume"),
        ["settings.csv"] = ("CSV kaydı tut", "Write CSV log"),
        ["settings.startup"] = ("Windows ile başlat", "Start with Windows"),
        ["settings.interval"] = ("Okuma aralığı (sn)", "Poll interval (s)"),
        ["settings.theme"] = ("Tema", "Theme"),
        ["settings.language"] = ("Dil", "Language"),
        ["settings.enabled"] = ("Etkin", "Enabled"),
        ["settings.warn"] = ("Uyarı", "Warn"),
        ["settings.crit"] = ("Kritik", "Critical"),
        ["settings.danger"] = ("Tehlike", "Danger"),
        ["settings.save"] = ("Kaydet", "Save"),
        ["settings.cancel"] = ("İptal", "Cancel"),
        ["settings.startupFailed"] = ("Otomatik başlangıç ayarlanamadı. Bu ayar için yönetici izni gerekir.", "Could not configure auto-start. This setting requires administrator rights."),
        ["settings.languageRestart"] = ("Dil değişikliği hemen uygulanır.", "Language changes apply immediately."),

        // wizard
        ["wizard.title"] = ("TempWatch'a hoş geldin", "Welcome to TempWatch"),
        ["wizard.subtitle"] = ("Laptopun ısınmadan önce seni uyarır.", "It warns you before your laptop overheats."),
        ["wizard.language"] = ("Dil", "Language"),
        ["wizard.sensors"] = ("İzlenecek sensörler", "Sensors to monitor"),
        ["wizard.profile"] = ("Eşik profili", "Threshold profile"),
        ["wizard.profile.balanced"] = ("Dengeli (önerilen)", "Balanced (recommended)"),
        ["wizard.profile.cool"] = ("Serin tut", "Keep it cool"),
        ["wizard.profile.extreme"] = ("Sadece aşırı sıcakta", "Only when extremely hot"),
        ["wizard.startup"] = ("Windows açılınca otomatik başlat", "Start automatically with Windows"),
        ["wizard.start"] = ("Başla", "Start"),
        ["wizard.skip"] = ("Şimdilik geç", "Skip for now"),
        ["wizard.unavailable"] = ("Sensör bulunamadı — demo verisiyle çalışıyor.", "No sensors found — running with demo data."),

        // about / diagnostics
        ["about.title"] = ("Hakkında", "About"),
        ["about.text"] = ("TempWatch %1\n\nLaptop sıcaklığını izler, eşik aşıldığında sessizce veya sesli uyarır.\n\nLibreHardwareMonitor ile çalışır. MIT lisansı altında açık kaynaktır.", "TempWatch %1\n\nMonitors laptop temperatures and warns silently or with sound when thresholds are exceeded.\n\nPowered by LibreHardwareMonitor. Open source under the MIT license."),
        ["about.ok"] = ("Tamam", "OK"),
        ["diag.created"] = ("Tanılama dosyası oluşturuldu:\n%1", "Diagnostics file created:\n%1"),
        ["diag.failed"] = ("Tanılama dosyası oluşturulamadı.", "Could not create the diagnostics file."),
        ["error.sensors"] = ("Sensörler okunamadı: %1", "Could not read sensors: %1")
    };
}
