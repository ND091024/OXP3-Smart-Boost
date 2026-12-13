<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · **Español** · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.6.4 · 2026-12-13**  
> La aplicación admite 8 idiomas y usa el de Windows por defecto. Cámbielo en el selector superior de ajustes, cierre la aplicación por completo y vuelva a abrirla.

# OXP3 Smart Boost

Activa el turbo de la CPU al iniciar un juego registrado. Al cerrar el último, desactiva el turbo y restaura los límites de frecuencia que modificó.

**Windows 11 x64 · .NET Framework 4.8**  
**Solo ONEXPLAYER 3**. El X2 Mini con G3E tampoco es compatible. Los cambios en Windows y OneXConsole pueden aumentar la temperatura y el consumo o provocar inestabilidad.

> [!WARNING]
> **La instalación y el uso son responsabilidad de quien instala el programa.** Herramienta no oficial. Guarda una copia de tus datos y ajustes antes de empezar.

**[Descargar · v0.6.4 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/raw/refs/heads/main/downloads/OXP3-Smart-Boost-v0.6.4.zip)** · [Guía completa · 한국어](README.txt)

## Primeros pasos

1. Antes de actualizar, cierra los juegos, espera a que aparezca OFF y cierra la versión anterior. Extrae el ZIP y ejecuta `OXP3Boost.exe`.
2. Añade el EXE del juego. Smart es el modo predeterminado. Elige Full por juego para quitar los límites adicionales de la aplicación.
3. Para el control térmico, activa los sensores de HWiNFO y Shared Memory Support. Comprueba CPU Package en `Frecuencia y diagnóstico`.

## Funcionamiento

Smart limita los núcleos P / E + LP E a 3000 / 2000 MHz. A partir de 78 °C reduce los límites a 2800 / 1800 MHz y los restaura a 75 °C o menos. Se respetan los límites inferiores existentes.

Sin sensor, Smart usa los valores iniciales. Si pierde la señal, conserva los últimos límites. Cerrar la ventana mantiene la supervisión. Tras un fallo, vuelve a abrir la aplicación y verifica la restauración antes de borrar los ajustes.

[TESTS](source/TESTS.txt) · [BUILD](source/build.cmd)
