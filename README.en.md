<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · **English** · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.7.2 · 2026-12-16**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

Turns CPU boost on for registered games. When the last one exits, the app disables boost and restores the clock limits it changed.

**Windows 11 x64 · .NET Framework 4.8**  
**ONEXPLAYER 3 only**. X2 Mini is unsupported even with G3E. Changes to Windows and OneXConsole power settings can increase heat and power use or cause instability.

> [!WARNING]
> **You are responsible for installing and using this software.** This is an unofficial utility. Back up your data and settings first.

**[Download · v0.7.2 Setup.exe](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/OXP3_Smart_Boost_Setup_v0.7.2.exe)** · [Full guide · 한국어](README.txt) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt)


Exit the app and games and run the installer. `OXP3_Smart_Boost_Setup_v0.7.2.exe` → **OXP3 Smart Boost** · TDP → OneXConsole

**Hide** and **Exit** are at the bottom right of Home, Settings and CPU diagnostics. During a game or test you can queue an exit after cleanup. Reopen the window to cancel.

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.2.md) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt) · [Build](source/build.cmd)
