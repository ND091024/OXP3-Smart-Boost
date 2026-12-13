<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · **日本語** · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.6.4 · 2026-12-13**  
> アプリが8言語に対応しました。既定は Windows の表示言語です。設定画面上部で変更後、アプリを完全に終了して再起動してください。

# OXP3 Smart Boost

登録したゲームの起動時に CPU ブーストを有効にします。最後の登録ゲームを終了すると、ブーストを無効にして変更した周波数上限を元に戻します。

**Windows 11 x64 · .NET Framework 4.8**  
**ONEXPLAYER 3 専用**。同じ G3E の X2 Mini も対象外です。Windows と OneXConsole の設定変更により発熱や消費電力の増加、動作の不安定化が起こる場合があります。

> [!WARNING]
> **インストールと使用はご自身の責任で行ってください。** 非公式ツールです。事前にデータと設定をバックアップしてください。

**[ダウンロード · v0.6.4 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/raw/refs/heads/main/downloads/OXP3-Smart-Boost-v0.6.4.zip)** · [詳細ガイド · 한국어](README.txt)

## 導入手順

1. 更新時はゲームを終了し、OFF を確認して旧版を終了します。ZIP を展開して `OXP3Boost.exe` を起動します。
2. ゲームの EXE を登録します。既定は Smart です。ゲームごとに Full を選ぶとアプリ独自の上限を解除できます。
3. 温度連動には HWiNFO のセンサーと Shared Memory Support を有効にし、`クロックと診断` で CPU Package を確認します。

## 動作の仕組み

Smart の P / E + LP E 上限は通常 3,000 / 2,000 MHz です。78°C 以上で 2,800 / 1,800 MHz に引き下げ、75°C 以下で戻します。既存の上限が低い場合はそちらを優先します。

センサーなしでは通常値で開始し、通信が途切れた場合は直前の値を維持します。ウィンドウを閉じても監視は続きます。異常終了後は設定を削除せず、再起動して復元を確認してください。

[TESTS](source/TESTS.txt) · [BUILD](source/build.cmd)
