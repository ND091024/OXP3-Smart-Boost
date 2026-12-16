<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · **Deutsch** · [Français](README.fr.md)

> **v0.7.2 · 2026-12-16**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

Aktiviert den CPU-Boost für registrierte Spiele. Nach dem letzten Spiel schaltet die App den Boost aus und stellt die geänderten Taktgrenzen wieder her.

**Windows 11 x64 · .NET Framework 4.8**  
**Nur ONEXPLAYER 3**. Auch der X2 Mini mit G3E wird nicht unterstützt. Änderungen in Windows und OneXConsole können Temperatur und Stromverbrauch erhöhen oder zu Instabilität führen.

> [!WARNING]
> **Installation und Nutzung erfolgen auf eigene Verantwortung.** Inoffizielles Hilfsprogramm. Sichern Sie zuerst Ihre Daten und Einstellungen.

**[Download · v0.7.2 Setup.exe](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/OXP3_Smart_Boost_Setup_v0.7.2.exe)** · [Ausführliche Anleitung · 한국어](README.txt) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt)


App und Spiele schließen und das Installationsprogramm starten. `OXP3_Smart_Boost_Setup_v0.7.2.exe` → **OXP3 Smart Boost** · TDP → OneXConsole

Ausblenden und Beenden stehen auf der Startseite, in den Einstellungen und in der CPU-Diagnose unten rechts. Während eines Spiels oder Tests kann die App nach dem Zurücksetzen schließen. Erneutes Öffnen hebt die Vormerkung auf.

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.2.md) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt) · [Build](source/build.cmd)
