<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · **Deutsch** · [Français](README.fr.md)

> **v0.6.4 · 2026-12-13**  
> Die App unterstützt 8 Sprachen und übernimmt standardmäßig die Windows-Sprache. In den Einstellungen oben ändern, die App vollständig beenden und neu öffnen.

# OXP3 Smart Boost

Aktiviert den CPU-Boost für registrierte Spiele. Nach dem letzten Spiel schaltet die App den Boost aus und stellt die geänderten Taktgrenzen wieder her.

**Windows 11 x64 · .NET Framework 4.8**  
**Nur ONEXPLAYER 3**. Auch der X2 Mini mit G3E wird nicht unterstützt. Änderungen in Windows und OneXConsole können Temperatur und Stromverbrauch erhöhen oder zu Instabilität führen.

> [!WARNING]
> **Installation und Nutzung erfolgen auf eigene Verantwortung.** Inoffizielles Hilfsprogramm. Sichern Sie zuerst Ihre Daten und Einstellungen.

**[Download · v0.6.4 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/raw/refs/heads/main/downloads/OXP3-Smart-Boost-v0.6.4.zip)** · [Ausführliche Anleitung · 한국어](README.txt)

## Einrichtung

1. Schließen Sie vor dem Update alle Spiele, warten Sie auf OFF und beenden Sie die alte Version. Entpacken Sie die ZIP-Datei und starten Sie `OXP3Boost.exe`.
2. Fügen Sie die EXE-Datei des Spiels hinzu. Smart ist voreingestellt. Mit Full entfallen die zusätzlichen Taktgrenzen der App für dieses Spiel.
3. Aktivieren Sie für die Temperaturregelung die HWiNFO-Sensoren und Shared Memory Support. Prüfen Sie CPU Package unter `Taktrate und Diagnose`.

## Funktionsweise

Smart begrenzt P / E + LP E auf 3.000 / 2.000 MHz. Ab 78 °C sinken die Grenzen auf 2.800 / 1.800 MHz. Bei 75 °C oder weniger gelten wieder die Ausgangswerte. Niedrigere bestehende Grenzen haben Vorrang.

Ohne Sensor startet Smart mit den Standardwerten. Bei Signalverlust bleiben die letzten Grenzen aktiv. Die Überwachung läuft bei geschlossenem Fenster weiter. Öffnen Sie die App nach einem Absturz erneut und prüfen Sie die Wiederherstellung, bevor Sie Einstellungen löschen.

[TESTS](source/TESTS.txt) · [BUILD](source/build.cmd)
