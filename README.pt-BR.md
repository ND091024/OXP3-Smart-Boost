<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · **Português (BR)** · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.7.2 · 2026-12-16**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

Ativa o turbo da CPU ao abrir um jogo cadastrado. Quando o último jogo cadastrado fecha, o aplicativo desativa o turbo e restaura os limites de frequência que alterou.

**Windows 11 x64 · .NET Framework 4.8**  
**Somente ONEXPLAYER 3**. O X2 Mini com G3E também não é compatível. Os ajustes no Windows e no OneXConsole podem aumentar o consumo e a temperatura ou causar instabilidade.

> [!WARNING]
> **A instalação e o uso são de responsabilidade de quem instala o programa.** Ferramenta não oficial. Faça backup dos dados e das configurações antes de começar.

**[Baixar · v0.7.2 Setup.exe](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/OXP3_Smart_Boost_Setup_v0.7.2.exe)** · [Guia completo · 한국어](README.txt) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt)


Feche o aplicativo e os jogos e execute o instalador. `OXP3_Smart_Boost_Setup_v0.7.2.exe` → **OXP3 Smart Boost** · TDP → OneXConsole

Ocultar e Sair ficam no canto inferior direito de Início, Ajustes e Diagnóstico. Durante um jogo ou teste, agende a saída após a restauração. Reabra a janela para cancelar.

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.2.md) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt) · [Build](source/build.cmd)
