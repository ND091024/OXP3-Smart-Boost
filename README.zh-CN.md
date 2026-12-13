<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · **简体中文** · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.6.4 · 2026-12-13**  
> 应用现支持 8 种语言，默认跟随 Windows 显示语言。在设置顶部中更改后，请完全退出并重新打开应用。

# OXP3 Smart Boost

启动已登记的游戏时开启 CPU 睿频。最后一个已登记的游戏退出后，应用会关闭睿频并恢复它修改过的频率上限。

**Windows 11 x64 · .NET Framework 4.8**  
**仅支持 ONEXPLAYER 3**，不支持同样搭载 G3E 的 X2 Mini。修改 Windows 和 OneXConsole 的电源设置可能增加发热和耗电，或导致系统不稳定。

> [!WARNING]
> **安装和使用本软件的责任由安装者本人承担。** 这是非官方工具。请先备份数据和设置。

**[下载 · v0.6.4 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/raw/refs/heads/main/downloads/OXP3-Smart-Boost-v0.6.4.zip)** · [详细指南 · 한국어](README.txt)

## 快速入门

1. 更新前请退出游戏，等状态变为 OFF 后关闭旧版。解压 ZIP 并运行 `OXP3Boost.exe`。
2. 添加游戏 EXE 文件。默认使用 Smart，可为单款游戏选择 Full，解除应用额外设置的上限。
3. 如需温度联动，请开启 HWiNFO 传感器和 Shared Memory Support，并在 `频率和诊断` 中确认 CPU Package 温度。

## 工作原理

Smart 默认将 P / E + LP E 上限设为 3,000 / 2,000 MHz。达到 78°C 时降至 2,800 / 1,800 MHz，降至 75°C 或以下时恢复。已有的更低上限优先。

没有传感器时以默认上限启动。传感器断开后保留最后的上限。关闭窗口后监控仍会继续。异常退出后请重新启动应用并确认设置已恢复，切勿提前删除设置。

[TESTS](source/TESTS.txt) · [BUILD](source/build.cmd)
