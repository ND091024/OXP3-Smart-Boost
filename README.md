<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

**한국어** · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.6.4 · 2026-12-13**  
> 앱 화면이 8개 언어를 지원합니다. 기본값은 Windows 표시 언어입니다. 설정 화면 상단에서 변경한 뒤 앱을 완전히 종료하고 다시 실행하세요.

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

**[v0.6.4 ZIP 다운로드 · OXP3 전용](https://github.com/ND091024/OXP3-Smart-Boost/raw/refs/heads/main/downloads/OXP3-Smart-Boost-v0.6.4.zip)** · [설치 및 사용 설명서](README.txt) · [검증 기록](source/TESTS.txt)

## 시작하기

1. ZIP을 풀고 `OXP3Boost.exe`를 실행합니다. 업데이트 전에는 게임을 닫고 기존 앱이 OFF로 돌아온 후 앱을 종료하세요.
2. 게임의 EXE를 등록합니다. 기본 모드는 Smart이며 게임별로 Full을 선택할 수 있습니다.
3. 온도 연동을 쓰려면 HWiNFO의 센서와 Shared Memory Support를 켜고 **코어 클럭 · 진단**에서 CPU Package 온도를 확인하세요.
4. 창을 닫아도 감시는 계속됩니다. 같은 EXE를 다시 열면 설정 창이 표시됩니다. Steam에 비 Steam 게임으로 등록할 수 있습니다.

## Smart 동작

두 코어 그룹으로 인식되는 OXP3의 Windows 주파수 상한입니다. 더 낮은 기존 상한이 있으면 유지합니다.

| 단계 | 전환 조건 | P | E + LP E |
| --- | --- | ---: | ---: |
| 기본 | 시작 또는 75°C 이하로 복귀 | 3,000 MHz | 2,000 MHz |
| 저발열 | 78°C 이상 | 2,800 MHz | 1,800 MHz |

두 단계 모두 부스트를 켭니다. 75°C 초과 78°C 미만에서는 직전 단계를 유지합니다. 센서가 없으면 기본 단계에서 시작하며, 게임 중 연결이 끊기면 마지막 단계를 유지합니다. Full은 앱의 추가 상한을 해제합니다. TDP와 팬 설정은 변경하지 않습니다.

## 주의 및 빌드

Windows 전원 정책과 OneXConsole의 부스트 설정을 변경하는 비공식 도구입니다. 온도가 80°C 미만으로 유지되거나 특정 프레임에 도달한다고 보장하지 않습니다. 비정상 종료 후에는 앱을 다시 열어 복구를 확인하세요. 복구 전에는 설정 폴더를 삭제하지 마세요.

소스에서 빌드하려면 Windows에서 [source/build.cmd](source/build.cmd)를 실행하세요. v0.6.3은 HWiNFO SM2 서명 판독을 수정하고 센서 진단 정보를 추가했습니다.
