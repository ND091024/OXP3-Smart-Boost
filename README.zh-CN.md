<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · **简体中文** · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.7.2 · 2026-12-16**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

启动已登记的游戏时开启 CPU 睿频。最后一个已登记的游戏退出后，应用会关闭睿频并恢复它修改过的频率上限。

**Windows 11 x64 · .NET Framework 4.8**  
**仅支持 ONEXPLAYER 3**，不支持同样搭载 G3E 的 X2 Mini。修改 Windows 和 OneXConsole 的电源设置可能增加发热和耗电，或导致系统不稳定。

> [!WARNING]
> **安装和使用本软件的责任由安装者本人承担。** 这是非官方工具。请先备份数据和设置。

**[下载 · v0.7.2 Setup.exe](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/OXP3_Smart_Boost_Setup_v0.7.2.exe)** · [详细指南 · 한국어](README.txt) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt)


退出应用和游戏，然后运行安装程序。 `OXP3_Smart_Boost_Setup_v0.7.2.exe` → **OXP3 Smart Boost** · TDP → OneXConsole

主页、设置和 CPU 诊断页面右下方均可隐藏或退出。游戏或测试期间可预约在恢复后退出，重新打开窗口即可取消。

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.2.md) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt) · [Build](source/build.cmd)
