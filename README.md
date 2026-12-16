<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

**한국어** · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.7.2 · 2026-12-16**  
> Smart Boost · 4 CPU profiles · Windows 11 x64 · .NET Framework 4.8

# OXP3 Smart Boost

ONEXPLAYER 3에서 등록한 게임을 실행하면 CPU 부스트를 켜고, 마지막 등록 게임이 끝나면 부스트를 끄고 앱이 변경한 주파수 상한을 복구합니다. Windows 11 x64 및 .NET Framework 4.8용 개인 제작 유틸리티입니다.

**대상 기기 | ONEXPLAYER 3 (OXP3) 전용**

다른 ONEXPLAYER 모델과 타사 기기는 지원 대상에서 제외됩니다. 같은 G3E를 탑재한 X2 Mini도 해당하지 않습니다.

> [!WARNING]
> **설치 및 사용에 대한 책임은 설치자 본인에게 있습니다.**
>
> 이 앱은 Windows 전원 정책과 OneXConsole의 CPU 부스트 설정을 변경합니다. 발열과 전력 소모가 늘거나 시스템이 불안정해질 수 있습니다. 온도 센서 연결이 끊기면 자동 온도 조절이 제한됩니다. 설치 전에 기존 전원 설정을 기록하고, 이상이 생기면 게임을 종료한 뒤 부스트와 상한의 복구 여부를 확인하세요.
>
> 제조사의 공식 제품이 아닌 개인 제작 도구입니다. 설치자는 기기와의 호환성을 확인하고 중요한 데이터를 백업한 뒤 설치 여부를 직접 결정하세요. 모든 환경에서의 정상 동작은 보장되지 않습니다.
>
> 이 안내는 관련 법령에 따라 배제하거나 제한할 수 없는 책임을 면제하지 않습니다. 제3자 구성 요소에는 해당 라이선스가 적용됩니다.

**[v0.7.2 Setup.exe 다운로드 · OXP3 전용](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/OXP3_Smart_Boost_Setup_v0.7.2.exe)** · [설치 및 사용 설명서](README.txt) · [검증 기록](source/TESTS.txt) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt)


앱과 게임을 종료한 뒤 설치 파일을 실행하세요. `OXP3_Smart_Boost_Setup_v0.7.2.exe` → **OXP3 Smart Boost** · TDP → OneXConsole

홈·설정·코어 진단 오른쪽 아래에서 **창 숨기기**와 **앱 종료**를 선택할 수 있습니다. 게임이나 테스트 중에는 종료를 예약하고, 복구가 끝나기 전에 창을 다시 열면 예약이 취소됩니다.

**HWiNFO → Sensors → Shared Memory Support → CPU Package**

| CPU Boost | CPU Package | P / E (MHz) |
| --- | --- | --- |
| Performance | <70°C & CPU ≥2.0 × 3s | 3400 / 2200 |
| Smart | Default | 3000 / 2000 |
| Cool | ≥78°C | 2800 / 1800 |
| Thermal limit | ≥82°C × 5s | 2600 / 1600 |

LP-E 1500 MHz · CPU 2.0 = 2 CPU seconds / second · AC + DC

[Release notes](RELEASE_NOTES_v0.7.2.md) · [SHA-256](https://github.com/ND091024/OXP3-Smart-Boost/releases/download/v0.7.2/SHA256SUMS.txt) · [Build](source/build.cmd)

온도 연동에는 HWiNFO 공유 메모리가 필요합니다. 센서가 없으면 스마트로 시작합니다. 게임 CPU 2.0은 논리 코어 2개 분량입니다. 실제 상한은 Windows 코어 그룹과 기존 제한을 따릅니다. 설정 · 진단에서 언어를 바꾼 뒤 앱을 다시 실행하세요.
