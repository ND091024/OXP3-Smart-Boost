<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · **Deutsch** · [Français](README.fr.md)

> **v0.7.0 · 2026-12-15**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

Aktiviert den CPU-Boost für registrierte Spiele. Nach dem letzten Spiel schaltet die App den Boost aus und stellt die geänderten Taktgrenzen wieder her.

**Windows 11 x64 · .NET Framework 4.8**  
**Nur ONEXPLAYER 3**. Auch der X2 Mini mit G3E wird nicht unterstützt. Änderungen in Windows und OneXConsole können Temperatur und Stromverbrauch erhöhen oder zu Instabilität führen.

> [!WARNING]
> **Installation und Nutzung erfolgen auf eigene Verantwortung.** Inoffizielles Hilfsprogramm. Sichern Sie zuerst Ihre Daten und Einstellungen.

**[Download · v0.7.0 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.0/OXP3-Smart-Boost-v0.7.0.zip)** · [Ausführliche Anleitung · 한국어](README.txt)


Spiele und alte Version beenden. In einen neuen Ordner entpacken und Start-Admin.cmd ausführen. Spiel-EXE registrieren, Überwachung einschalten und bei Bedarf Autostart erneut aktivieren. Full wechselt zu Smart. Leistung in OneXConsole einstellen.

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.0.md) · [SHA-256](downloads/SHA256SUMS.txt) · [Build](source/build.cmd)
