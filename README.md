# TempWatch

[![GitHub](https://img.shields.io/badge/GitHub-meruto187/TempWatch-181717?logo=github)](https://github.com/meruto187/TempWatch)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

Laptop sıcaklığını görev çubuğu tepsisinden izleyen, eşikler aşıldığında Steam
tarzı sıcak uyarılar gösteren hafif bir Windows uygulaması. CPU ve GPU
sıcaklıklarını okur, iki GPU'yu ayrı ayrı izler ve uyarıya tıkladığınızda
soğutma önerileri sunar.

> **Yalnızca resmî sürümlerden indirin.** Bu uygulamanın güvenilir tek kaynağı
> GitHub **Releases** sayfasıdır. Başka sitelerden indirilen dosyaları
> çalıştırmayın.

---

## Özellikler

- **Çapraz donanım:** Intel / AMD CPU, NVIDIA / AMD / Intel GPU (iGPU + dGPU
  ayrı ayrı). Fan sensörü varsa gösterilir.
- **Kademeli uyarılar** (Windows tepsi balonu değil, ekranın altından kayan
  Steam tarzı bildirim):
  - ~80 °C — sessiz balon / ikon rengi değişir
  - ~90 °C — kısa uyarı sesi
  - ~100 °C — sert alarm + kırmızı ikon/balon
  - 100 °C üzeri sürerse (60 sn / 180 sn) alarm yükselir, 30 sn'de bir tekrarlar
- **Uyarıya tıkla:** ayrıntılı sıcaklıklar ve uygulanabilir soğutma önerileri.
- **Tema:** Windows temasını izler; Sistem / Açık / Koyu olarak değiştirilebilir.
- **Dil:** Türkçe / English.
- **Grafik:** son 10 dakikalık sıcaklık eğrisi (maks/ort).
- **CSV kaydı:** sıcaklıkları `%APPDATA%\TempWatch\logs` altına yazar.
- **Otomatik başlatma:** UAC istemi olmadan açılış (Görev Zamanlayıcı,
  `HighestAvailable`).
- **İlk çalıştırma sihirbazı:** dil, sensör seçimi, eşik profili, otomatik başlat.
- **Eşik profilleri:** Dengeli, Serin tut, Sadece aşırı sıcakta.
- **Gizlilik:** telemetri yok, ağ bağlantısı yok; her şey yerelde.

## Uyarı seviyeleri

| Seviye | Varsayılan (CPU / iGPU) | Ayrık GPU | Davranış |
| --- | --- | --- | --- |
| Uyarı | 80 °C | 78 °C | Sessiz balon, ikon turuncu |
| Kritik | 90 °C | 87 °C | Kısa uyarı sesi, ikon kırmızı |
| Tehlike | 100 °C | 95 °C | Sert alarm, kırmızı yanıp sönen ikon |
| Israrcı | 100 °C üzeri | 95 °C üzeri | 60 sn / 180 sn'de yükselir, 30 sn'de bir tekrar |

Eşikler ayarlardan sensör bazında değiştirilebilir. Histerezis 3 °C'dir; küçük
dalgalanmalar gereksiz uyarı üretmez.

## Desteklenen donanım

Sıcaklık okuma [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
üzerinden yapılır. Yaygın olarak desteklenen:

- **CPU:** Intel (Core / Core Ultra), AMD Ryzen (Tctl/Tdie, paket sıcaklığı)
- **GPU:** NVIDIA (NVAPI), AMD (ADL), Intel (iGPU)
- **Fan:** anakart / gömülü denetleyici üzerinden okunabiliyorsa

> Bazı yeni Intel platformlarında (ör. Core Ultra "Arrow Lake" / "Lunar Lake"
> sınıfı) LibreHardwareMonitor sürücü düzeyinde sıcaklık açığa çıkarmayabilir.
> Bu durumda uygulama bunu açıkça bildirir. Fan ve ayrık GPU, pil tasarrufu için
> kapalıyken okunamayabilir.

## Gereksinimler

- Windows 10 / 11, 64-bit
- Yönetici (UAC) onayı — CPU sıcaklık sensörleri için gereklidir. Uygulama
  açılışta kendini yükseltir; yükseltme reddedilirse sınırlı modda çalışır.
- .NET kurulumu **gerekmez** (yayın self-contained tek dosyadır).

## İndirme ve kurulum

1. [GitHub Releases](https://github.com/meruto187/TempWatch/releases) sayfasından en son `TempWatch-<sürüm>-win-x64.zip`
   dosyasını indirin.
2. ZIP'i bir klasöre açın.
3. `TempWatch.exe` dosyasını çalıştırın (kurulum yok, taşınabilir).
4. Windows **SmartScreen** "Windows korumalı bilgisayarınızı korudu" uyarısı
   gösterirse:
   **Ek bilgi → Yine de çalıştır**.
5. İlk açılışta gelen **UAC** onayını verin (CPU sıcaklıkları için).

Uygulama sistem tepsisine yerleşir. Simgeye sol tıklayınca panel açılır.

## İndirmeyi doğrulama (SHA-256 + VirusTotal)

Her sürüm notunda dosyanın **SHA-256** özeti ve bir **VirusTotal** bağlantısı
yayımlanır:

```
https://www.virustotal.com/gui/file/<SHA-256>
```

İndirdiğiniz ZIP'in özetini PowerShell ile kontrol edebilirsiniz:

```powershell
Get-FileHash .\TempWatch-<sürüm>-win-x64.zip -Algorithm SHA256
```

Çıkan özet, sürüm notundaki değerle **birebir** aynı olmalıdır. Eşleşmiyorsa
dosyayı çalıştırmayın.

> VirusTotal bağlantısı, yayımlanan dosyanın topluluk taramasıdır; imzasız
> olduğu için birkaç motor "sezgisel" uyarı verebilir. Bu, tek dosyalı .NET
> uygulamalarında sık görülür. Resmî SHA-256 doğrulaması esastır.

## Kullanım

- **Tepsi simgesi:** sıcaklık seviyesine göre renk değiştirir; tehlike anında
  yanıp söner.
- **Sol tık:** panel (anlık sıcaklıklar, grafik, fan, düğmeler).
- **Uyarıya tıkla:** soğutma önerileri.
- **Sustur:** uyarıları 10 dakika kapatır.
- **CSV:** kaydı açar/kapatır.
- **Ayarlar:** eşikler, tema, dil, ses, okuma aralığı, otomatik başlatma.

### Veriler nerede?

| İçerik | Konum |
| --- | --- |
| Ayarlar | `%APPDATA%\TempWatch\settings.json` |
| CSV kayıtları | `%APPDATA%\TempWatch\logs\` |
| Tanılama | `%APPDATA%\TempWatch\diagnostics\` |
| Çökme / iz kaydı | `%APPDATA%\TempWatch\crash.log`, `trace.log` |

### Sensör tanılama

Bir cihazda sıcaklık görünmüyorsa yönetici olarak şu komutu çalıştırın; tüm
sensörleri `diagnostics\sensors.txt` dosyasına yazar:

```powershell
.\TempWatch.exe --probe
```

## Geliştirme

```powershell
# Derle
dotnet build src/TempWatch/TempWatch.csproj

# Demo modu (yönetici gerekmez, yapay sıcaklık üretir)
dotnet run --project src/TempWatch -- --demo

# Yayın paketi (self-contained, tek dosya) + SHA-256
pwsh -File build/publish.ps1
```

Yararlı bayraklar: `--demo`, `--probe`, `--no-elevate`, `--show-panel`,
`--pin-panel`, `--test-notify`, `--no-wizard`, `--test-tips`,
`--test-settings`, `--test-wizard`.

## Lisans

[MIT](LICENSE) © 2026 TempWatch contributors.

Üçüncü taraf bileşenler ve lisansları: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
(LibreHardwareMonitor — MPL-2.0; Google Sans — OFL-1.1).

---

## English

TempWatch is a lightweight Windows tray app that monitors laptop CPU/GPU
temperatures and raises Steam-style slide-in alerts at configurable thresholds.
It supports Intel/AMD CPUs and NVIDIA/AMD/Intel GPUs (both GPUs tracked
separately), optional fan RPM, a live temperature graph, CSV logging, theme and
language selection (TR/EN), and UAC-free autostart via Task Scheduler.

- **Download only from the official GitHub Releases page.**
- If SmartScreen warns, choose **More info → Run anyway**.
- Verify the download with the **SHA-256** and **VirusTotal** link in the
  release notes (`https://www.virustotal.com/gui/file/<SHA-256>`).
- Admin/UAC is required for CPU temperature sensors; the app self-elevates.
- No telemetry, no network access. Data stays in `%APPDATA%\TempWatch`.

Build a release with `pwsh -File build/publish.ps1` (self-contained single file,
SHA-256 printed). Licensed under MIT.
