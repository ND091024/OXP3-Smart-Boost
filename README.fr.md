<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · **Français**

> **v0.7.2 · 2026-12-16**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

Active le boost CPU pour les jeux enregistrés. À la fermeture du dernier jeu, l’application désactive le boost et restaure les limites de fréquence modifiées.

**Windows 11 x64 · .NET Framework 4.8**  
**ONEXPLAYER 3 uniquement**, même si le X2 Mini utilise le même G3E. Les réglages de Windows et OneXConsole peuvent augmenter la température et la consommation ou rendre le système instable.

> [!WARNING]
> **Vous assumez la responsabilité de l’installation et de l’utilisation du logiciel.** Cet outil est indépendant. Sauvegardez vos données et vos réglages avant de commencer.

**[Télécharger · v0.7.2 Setup.exe](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/OXP3_Smart_Boost_Setup_v0.7.2.exe)** · [Guide complet · 한국어](README.txt) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt)


Fermez l’application et les jeux, puis lancez le programme d’installation. `OXP3_Smart_Boost_Setup_v0.7.2.exe` → **OXP3 Smart Boost** · TDP → OneXConsole

Masquer et Quitter se trouvent en bas à droite des écrans d’accueil, de réglages et de diagnostic. En cours de jeu ou de test, programmez la fermeture après restauration. Rouvrez la fenêtre pour annuler.

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.2.md) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt) · [Build](source/build.cmd)
