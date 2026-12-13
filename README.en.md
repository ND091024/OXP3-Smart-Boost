<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · **English** · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.6.4 · 2026-12-13**  
> The app now supports 8 languages. It follows Windows by default. Change the language in the selector at the top of Settings, then exit fully and reopen.

# OXP3 Smart Boost

Turns CPU boost on for registered games. When the last one exits, the app disables boost and restores the clock limits it changed.

**Windows 11 x64 · .NET Framework 4.8**  
**ONEXPLAYER 3 only**. X2 Mini is unsupported even with G3E. Changes to Windows and OneXConsole power settings can increase heat and power use or cause instability.

> [!WARNING]
> **You are responsible for installing and using this software.** This is an unofficial utility. Back up your data and settings first.

**[Download · v0.6.4 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/raw/refs/heads/main/downloads/OXP3-Smart-Boost-v0.6.4.zip)** · [Full guide · 한국어](README.txt)

## Getting started

1. Before upgrading, close your games, wait for OFF and exit the previous version. Extract the ZIP and run `OXP3Boost.exe`.
2. Add the game EXE. Smart is the default. Choose Full per game to remove the extra limits imposed by the app.
3. For thermal control, enable HWiNFO sensors and Shared Memory Support. Check CPU Package under `Clocks and diagnostics`.

## How it works

Smart caps P / E + LP E at 3,000 / 2,000 MHz. At 78°C or higher the caps drop to 2,800 / 1,800 MHz. They return at 75°C or below. Lower existing limits take priority.

Without a sensor, Smart starts at the default limits. If readings stop, it keeps the last limits. Closing the window keeps monitoring active. Reopen the EXE to check recovery after a crash before deleting any settings.

[TESTS](source/TESTS.txt) · [BUILD](source/build.cmd)
