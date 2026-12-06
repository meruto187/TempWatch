# Third-Party Notices

TempWatch is distributed under the MIT License (see `LICENSE`). It bundles or
depends on the following third-party components. Their licenses are reproduced
or referenced below as required.

---

## LibreHardwareMonitorLib

- **Project:** LibreHardwareMonitor
- **Website:** https://github.com/LibreHardwareMonitor/LibreHardwareMonitor
- **NuGet:** LibreHardwareMonitorLib 0.9.6
- **License:** Mozilla Public License 2.0 (MPL-2.0)
- **Usage:** Hardware sensor access (CPU, GPU, motherboard, fan).

LibreHardwareMonitor is used as an unmodified NuGet binary reference. MPL-2.0
applies to that library; it does not require TempWatch's own source to be
relicensed. The full MPL-2.0 text is available at:
https://www.mozilla.org/en-US/MPL/2.0/

---

## Google Sans

- **Project:** Google Sans (family)
- **Source:** https://github.com/google/fonts (ofl/googlesans)
- **License:** SIL Open Font License 1.1 (OFL-1.1)
- **Usage:** Embedded UI font (Regular and Bold weights only).

The OFL text is included verbatim at `src/TempWatch/Assets/fonts/OFL.txt`.
Google Sans is a trademark of Google LLC. TempWatch is not affiliated with or
endorsed by Google.

---

## .NET 8 and Windows Forms

- **Project:** .NET Runtime / Windows Desktop Runtime
- **Website:** https://github.com/dotnet/runtime
- **License:** MIT License

When published self-contained, the .NET runtime is redistributed under its own
MIT license as part of the single-file executable.

---

## Icon and glyphs

UI glyphs (gear, close, question mark) are rendered with the system
**Segoe UI Symbol** font, which ships with Windows and is not redistributed.
