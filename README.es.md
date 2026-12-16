<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · **Español** · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.7.2 · 2026-12-16**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

Activa el turbo de la CPU al iniciar un juego registrado. Al cerrar el último, desactiva el turbo y restaura los límites de frecuencia que modificó.

**Windows 11 x64 · .NET Framework 4.8**  
**Solo ONEXPLAYER 3**. El X2 Mini con G3E tampoco es compatible. Los cambios en Windows y OneXConsole pueden aumentar la temperatura y el consumo o provocar inestabilidad.

> [!WARNING]
> **La instalación y el uso son responsabilidad de quien instala el programa.** Herramienta no oficial. Guarda una copia de tus datos y ajustes antes de empezar.

**[Descargar · v0.7.2 Setup.exe](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/OXP3_Smart_Boost_Setup_v0.7.2.exe)** · [Guía completa · 한국어](README.txt) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt)


Cierra la aplicación y los juegos y ejecuta el instalador. `OXP3_Smart_Boost_Setup_v0.7.2.exe` → **OXP3 Smart Boost** · TDP → OneXConsole

Ocultar y Salir están abajo a la derecha en Inicio, Ajustes y Diagnóstico. Durante un juego o prueba se puede programar la salida tras la restauración. Vuelve a abrir la ventana para cancelarla.

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.2.md) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt) · [Build](source/build.cmd)
