<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · **日本語** · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.7.0 · 2026-12-15**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

登録したゲームの起動時に CPU ブーストを有効にします。最後の登録ゲームを終了すると、ブーストを無効にして変更した周波数上限を元に戻します。

**Windows 11 x64 · .NET Framework 4.8**  
**ONEXPLAYER 3 専用**。同じ G3E の X2 Mini も対象外です。Windows と OneXConsole の設定変更により発熱や消費電力の増加、動作の不安定化が起こる場合があります。

> [!WARNING]
> **インストールと使用はご自身の責任で行ってください。** 非公式ツールです。事前にデータと設定をバックアップしてください。

**[ダウンロード · v0.7.0 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.0/OXP3-Smart-Boost-v0.7.0.zip)** · [詳細ガイド · 한국어](README.txt)


ゲームと旧版を終了し、新しいフォルダーに展開して Start-Admin.cmd を実行します。ゲームの EXE を登録し、監視を有効にします。自動起動は再設定してください。Full はスマートに移行します。電力は OneXConsole で設定します。

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.0.md) · [SHA-256](downloads/SHA256SUMS.txt) · [Build](source/build.cmd)
