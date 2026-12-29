<h1 align="center" id="top">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="brand/readme-logo-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="brand/readme-logo-light.svg">
  <img src="brand/readme-logo-light.svg" width="560" alt="ResetCast">
</picture>
</h1>

<div align="center">

**Codex 사용 한도 리셋을 방송하는 작은 레트로 TV**<br>
예보 · 예고 · 확정 · 내 한도 충전 확인

<a href="https://github.com/deuxdoom/ResetCast/releases/latest"><img src="https://img.shields.io/badge/%EB%8B%A4%EC%9A%B4%EB%A1%9C%EB%93%9C-Windows-4C8DDB?style=for-the-badge&labelColor=2f353a" alt="Windows용 다운로드"></a>
<a href="https://deuxdoom.github.io/ResetCast/?lang=ko#preview"><img src="https://img.shields.io/badge/%EC%9B%B9%EC%97%90%EC%84%9C%20%EC%B2%B4%ED%97%98%ED%95%98%EA%B8%B0-F2642D?style=for-the-badge" alt="웹에서 체험하기"></a>
<a href="https://deuxdoom.github.io/ResetCast/?lang=ko"><img src="https://img.shields.io/badge/%EA%B3%B5%EC%8B%9D%20%ED%99%88%ED%8E%98%EC%9D%B4%EC%A7%80-2f353a?style=for-the-badge&logo=github&logoColor=white" alt="공식 홈페이지"></a>
<a href="README.md"><img src="https://img.shields.io/badge/English-README-F7D9B5?style=for-the-badge&labelColor=2f353a" alt="English README"></a>

<a href="brand/widget-ko.png?raw=true"><img src="brand/widget-ko.png" width="880" alt="ResetCast TV의 여섯 가지 한글 화면: 다음 리셋까지 진행률, 24시간 예보, 리셋 예고 카운트다운, 리셋 확정, 5시간 한도 충전, 신호 없음"></a><br>
<sub>실제 렌더러로 그린 여섯 가지 화면 · 표시된 수치는 예시입니다</sub>

<p align="center">
  <a href="https://github.com/deuxdoom/ResetCast/releases/latest"><img src="https://img.shields.io/github/v/release/deuxdoom/ResetCast?sort=semver&style=flat&logo=github&logoColor=white&label=RELEASE&labelColor=2f353a&color=4C8DDB" alt="최신 릴리스"></a>
  <a href="https://github.com/deuxdoom/ResetCast/releases"><img src="https://img.shields.io/github/downloads/deuxdoom/ResetCast/total?style=flat&logo=github&logoColor=white&label=DOWNLOADS&labelColor=2f353a&color=7DB5F0" alt="전체 다운로드 수"></a>
  <img src="https://img.shields.io/badge/PLATFORM-WINDOWS%2010%201903%2B%20%7C%2011-0078d4?style=flat&logo=windows&logoColor=white&labelColor=2f353a" alt="지원 플랫폼: Windows 10 1903 이상과 Windows 11">
  <img src="https://img.shields.io/badge/SINGLE%20EXE-~185%20KiB-F2642D?style=flat&labelColor=2f353a" alt="약 185KiB 단일 실행 파일">
  <a href="#license"><img src="https://img.shields.io/badge/LICENSE-MIT-45F0A2?style=flat&labelColor=2f353a" alt="MIT 라이선스"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/C%23-.NET%20FRAMEWORK%204.8-512BD4?style=flat&labelColor=2f353a" alt="C#과 .NET Framework 4.8">
  <img src="https://img.shields.io/badge/DEPENDENCIES-0-45F0A2?style=flat&labelColor=2f353a" alt="외부 의존성 0개">
  <img src="https://img.shields.io/badge/RENDER-PIXEL%20TV%205%C3%977-5FE3FF?style=flat&labelColor=2f353a" alt="5×7 픽셀 글꼴을 쓰는 TV 렌더러">
  <a href="https://codex-reset.com/"><img src="https://img.shields.io/badge/DATA-CODEX--RESET.COM-FFB23E?style=flat&labelColor=2f353a" alt="데이터 출처: codex-reset.com"></a>
  <a href="https://developers.openai.com/codex/cli/"><img src="https://img.shields.io/badge/PERSONAL-CODEX%20CLI-13233B?style=flat&labelColor=2f353a" alt="개인 한도는 Codex CLI로 조회"></a>
</p>

<a href="#quick-start"><img src="https://img.shields.io/badge/%EB%B9%A0%EB%A5%B8%20%EC%8B%9C%EC%9E%91-F2642D?style=flat" alt="빠른 시작"></a>
<a href="#screens"><img src="https://img.shields.io/badge/%ED%99%94%EB%A9%B4%20%EC%9D%BD%EA%B8%B0-2f353a?style=flat" alt="화면 읽기"></a>
<a href="#how-it-works"><img src="https://img.shields.io/badge/%ED%99%95%EC%A0%95%20%EB%B0%A9%EC%8B%9D-2f353a?style=flat" alt="확정 방식"></a>
<a href="#controls"><img src="https://img.shields.io/badge/%EC%A1%B0%EC%9E%91-2f353a?style=flat" alt="조작"></a>
<a href="#settings"><img src="https://img.shields.io/badge/%EC%84%A4%EC%A0%95-2f353a?style=flat" alt="설정"></a>
<a href="#updates"><img src="https://img.shields.io/badge/%EC%97%85%EB%8D%B0%EC%9D%B4%ED%8A%B8-2f353a?style=flat" alt="업데이트"></a>
<a href="#pet"><img src="https://img.shields.io/badge/%ED%8E%AB%20%EB%AA%A8%EB%93%9C-2f353a?style=flat" alt="펫 모드"></a>
<a href="#faq"><img src="https://img.shields.io/badge/FAQ-2f353a?style=flat" alt="FAQ"></a>

</div>

전체 리셋 공지가 나왔더라도 내 계정에는 아직 반영되지 않았을 수 있습니다. ResetCast는 공개 리셋 신호와 내 5시간·주간 한도를 바탕화면 구석의 작은 화면 하나에 함께 보여 줍니다. 리셋이 확정되면 내 한도를 다시 조회해서, 실제로 돌아온 창이 어디인지 표시합니다.

| 원하는 작업 | 바로 시작하기 |
| --- | --- |
| 한도가 언제 리셋되는지 알기 | [빠른 시작](#quick-start) → [화면 읽기](#screens) |
| *내* 한도가 실제로 돌아왔는지 확인 | [확정 방식](#how-it-works) |
| 알림과 효과음 조정 | [조작](#controls) · [설정](#settings) |
| TV를 숨기고 알림만 받기 | [트레이로 숨기기](#controls) |
| 휴대폰으로 알림 받기 | [선택형 네트워크 기능](#optional) |
| TV 대신 펫으로 두기 | [펫 모드](#pet) |
| 새 버전으로 업데이트 | [업데이트](#updates) |

<a id="quick-start"></a>

## 🚀 빠른 시작

**준비물**　Windows 10 1903 이상 또는 Windows 11 · .NET Framework 4.8(Windows 기본 포함) · 개인 한도를 보려면 [Codex CLI](https://developers.openai.com/codex/cli/)

1. [최신 릴리스](https://github.com/deuxdoom/ResetCast/releases/latest)에서 **ResetCast.exe**를 내려받아 쓰기 가능한 개인 폴더에 둡니다. 처음 실행하면 같은 폴더에 `ResetCast.ini`가 생깁니다.
2. `Get-FileHash .\ResetCast.exe -Algorithm SHA256`의 결과를 같은 버전의 `SHA256SUMS.txt`와 비교합니다. 아직 코드 서명이 없어서 처음 실행할 때 SmartScreen 경고가 나올 수 있습니다.
3. 실행 후 리셋 정보를 읽는 동안 탁상시계가 먼저 보일 수 있습니다. 내 한도도 보려면 Codex CLI에 로그인하세요. CLI가 없어도 전체 리셋 알림은 받을 수 있습니다.
4. TV는 처음에 주 화면 오른쪽 아래에 나타납니다. 원하는 곳으로 끌면 다음 실행에도 위치를 기억합니다. 우클릭하면 크기, 효과음, 알림, **Windows 시작 시 실행**을 설정할 수 있습니다.

.NET 안내창이 뜨면 **다운로드 페이지 열기**를 선택하세요. [Microsoft 공식 페이지](https://dotnet.microsoft.com/ko-kr/download/dotnet-framework/net48)에서 **런타임**을 설치한 뒤 ResetCast를 다시 실행합니다. 이미 4.8 이상이 설치돼 있으면 Windows 업데이트와 복구 옵션을 확인하세요.

<a id="screens"></a>

## 📺 화면 읽기

[브라우저에서 TV를 조작해 보세요](https://deuxdoom.github.io/ResetCast/?lang=ko#preview). 예보 확률을 70%로 올려 보고, 예고음과 확정음을 들어 보세요. 사용률이 82%로 유지될 때와 0%로 줄었을 때의 차이도 비교할 수 있습니다. 펫과 탁상시계까지 로그인 없이 예시 데이터로 체험할 수 있습니다. 로컬에서는 `docs/index.html`을 브라우저로 여세요.

| 화면 | 의미 |
| --- | --- |
| **ON AIR** | 5시간 또는 주간 한도 주기에서 시간이 얼마나 지났는지 보여 줍니다. |
| **FORECAST** | 24시간 안에 리셋될 확률입니다. 기본 설정에서는 70% 이상일 때 주기마다 한 번 알립니다. |
| **WATCH** | 예고된 리셋 시간대까지 카운트다운합니다. 예고된 시각이 없으면 `--:--`로 표시합니다. |
| **LANDED** | 전체 리셋이 확인됐습니다. 화면 아래쪽에 내 사용률 변화를 표시합니다. 클릭하면 닫힙니다. |
| **REFILL** | 내 사용률이 실제로 내려갔습니다. 바가 가득 찬 것은 확인 과정이 끝났다는 뜻이며, 한도가 100% 남았다는 뜻은 아닙니다. |
| **NO SIGNAL** | 보고할 데이터가 없습니다. `*`는 자료가 오래됐거나 최근 조회에 실패한 값을 뜻합니다. |

LED 세 개는 왼쪽부터 전체 리셋 신호, 5시간 창, 주간 창을 나타냅니다. Windows 표시 언어가 한국어이면 TV 화면과 메뉴, 알림이 한글로 표시되고, 다른 언어에서는 [영어 화면](brand/widget.png)으로 표시됩니다.

<a id="how-it-works"></a>

## 🔁 확정 방식

```mermaid
flowchart LR
  F["FORECAST<br>24시간 확률"] --> W["WATCH<br>리셋 예고"]
  W --> L["LANDED<br>데이터로 확정"]
  L --> R["REFILL<br>내 사용률 감소"]
  classDef forecast fill:#DDF0FF,stroke:#4C8DDB,color:#13233B
  classDef watch fill:#FFE9C2,stroke:#FFB23E,color:#13233B
  classDef landed fill:#D9FBE9,stroke:#2E9E6A,color:#13233B
  class F forecast
  class W watch
  class L,R landed
```

> [!IMPORTANT]
> 예보 확률이나 카운트다운이 0에 도달한 것만으로는 확정 알림을 보내지 않습니다. 확정은 항상 새로 받은 데이터로 판단합니다.

**예고 시작까지**는 예고 구간이 열릴 때까지, **예고 마감까지**는 그 구간이 끝날 때까지 남은 시간입니다. 아래 날짜와 시각은 카운트다운이 끝나는 시점입니다. **리셋 확정!**에서는 공지에 기록된 실제 리셋 시각이 있으면 표시합니다.

날씨 도시를 선택하면 해당 도시의 시간대로 표시합니다. 서울은 한국 표준시(`KST`)입니다. 이전 버전에서 선택한 도시는 다음 날씨 조회 때 시간대를 자동으로 저장합니다. 시간대를 알 수 없으면 PC 시간대를 씁니다.

개인 한도는 각 창의 예정된 리셋 시각으로부터 20초 뒤에 다시 조회합니다. 사용률이 아직 내려가지 않았으면 30초, 60초, 120초 간격으로 다시 확인하고, 이후에는 120초마다 확인합니다. 10분 동안 감소를 확인하지 못하면 알림을 보내지 않고 미확인으로 표시합니다.

<details>
<summary><b>특징</b>　하루 종일 켜 두어도 되는 이유</summary>

- **약 185KiB, 파일 하나.** 설치 과정과 외부 패키지가 없습니다. Windows 10 1903 이상과 Windows 11에 기본으로 포함된 .NET Framework 4.8에서 실행됩니다.
- **중복 알림 없음.** 보낸 알림을 기록하므로, 앱을 다시 시작하거나 절전에서 복귀해도 지난 소식을 다시 알리지 않습니다. 처음 실행하기 전에 일어난 리셋은 기준값으로만 저장합니다.
- **안정적인 복구.** 절전 복귀, 시계 변경, 네트워크 복구 직후에 다시 조회합니다. 조회에 실패하면 마지막 값에 `*`를 붙여 그대로 표시합니다.
- **기본은 개인정보 보호.** 개인 한도는 로컬 Codex CLI로 조회합니다. 직접 조회를 따로 켜지 않는 한, 인증은 Codex CLI가 담당합니다.
- **출처를 배려하는 조회.** codex-reset.com에는 1분에 한 번을 넘지 않게 요청합니다. `429`와 `5xx` 오류가 나면 간격을 늘리고 `Retry-After`를 따르며, 화면에 출처를 표시합니다.
- **칩튠 알림.** 짧은 합성 효과음 두 가지와 Windows 알림을 제공하며, 각각 끌 수 있습니다.
- **스스로 업데이트.** 새 릴리스가 나오면 TV 모양 창으로 알려 줍니다. 받은 파일의 SHA-256과 버전을 확인한 뒤 교체하고 다시 실행합니다. 새 버전이 시작되지 않으면 이전 버전으로 되돌립니다.

</details>

<a id="controls"></a>

## 🖱️ 조작

기본적으로 **시간 경과 → 24시간 예보 → 잔여 한도 → 탁상시계** 순으로 15초마다 화면이 넘어갑니다. 데이터가 없는 채널은 건너뜁니다. 마우스를 올리거나 메뉴를 열면 순환이 멈추고 리셋 알림은 우선 표시됩니다.

<p align="center">
  <img src="docs/img/channels-ko.png" width="840" alt="5시간 한도 68%와 주간 한도 47%가 남은 화면, 손을 흔드는 펫, 날짜와 기온을 표시하는 시계">
  <br><sub>잔여 한도 · 펫 모드 · 날씨가 표시된 탁상시계</sub>
</p>

처음 시계로 시작하거나 날씨 지역을 선택하면 5초 뒤 준비된 채널로 넘어갑니다. 시계 고정 모드에서는 그대로 시각을 표시합니다. 시와 분 사이의 콜론은 2초마다 한 번 깜빡입니다.

| 조작 | 결과 |
| --- | --- |
| **드래그** | TV를 옮깁니다. 화면 가장자리에 붙고, 모니터마다 위치를 기억합니다. |
| **클릭** | 다음 채널을 30초간 유지한 뒤 자동 표시로 돌아옵니다. 전체 리셋 화면에서는 바닥글이 [데이터 출처](https://codex-reset.com/)를 엽니다. |
| **더블클릭** · `F5` | 즉시 새로고침합니다. 전체 리셋 정보는 서버가 정한 요청 간격을 지켜서 조회합니다. |
| **우클릭** | 크기, **항상 위**, **펫 모드**, 효과음, Windows 알림, 예보 기준, **Windows 시작 시 실행**을 설정합니다. **ResetCast 정보**에서 버전과 업데이트를 확인하거나 GitHub 저장소를 열 수 있습니다. **종료**로 앱을 닫습니다. 트레이 아이콘에서도 같은 메뉴를 사용할 수 있습니다. |
| **트레이로 숨기기** | TV나 트레이 아이콘을 우클릭하고 **트레이로 숨기기**를 선택합니다. 화면과 애니메이션이 멈춰도 한도 조회와 알림은 계속됩니다. 트레이 아이콘을 클릭하거나 우클릭 메뉴에서 **위젯 표시**를 선택하면 원래 위치에 다시 나타납니다. |
| **자동 채널 전환** | 예고와 확정도 선택한 간격(10·15·30·60초)만큼 표시한 뒤 넘어갑니다. 유효한 예고는 순환 중 다시 보입니다. **끄기**로 설정하면 예고가 유효한 동안 화면을 유지하고, 확정 화면은 클릭해서 닫습니다. |
| **가끔 딴짓하기** | 채널 전환과 별도로 대기 동작을 켜거나 끕니다. |
| **탁상시계** | **시계 고정**으로 PC의 시각과 날짜, 요일을 계속 보거나 **채널에 포함**으로 함께 넘깁니다. **날씨 지역 선택…**에서 도시를 검색하면 기온과 날씨도 표시합니다. |
| **알림 설정 → 예고음 듣기 · 확정음 듣기** | 두 효과음을 미리 들어 봅니다. 실제 알림은 발생하지 않으며 알림 이력도 바뀌지 않습니다. |

<details>
<summary><b>우클릭 메뉴와 날씨 지역 선택창 보기</b></summary>

TV를 우클릭하고 **탁상시계 → 날씨 지역 선택…**을 엽니다. 도시를 검색하고 목록에서 원하는 지역을 고른 뒤 **선택**을 누르세요.

<p align="center">
  <img src="brand/menu-ko.png" width="212" alt="트레이로 숨기기, 탁상시계, ResetCast 정보가 있는 우클릭 메뉴">
  <img src="brand/city-ko.png" width="436" alt="서울을 검색한 날씨 지역 선택창">
</p>

</details>

<a id="settings"></a>

## ⚙️ 설정

설정은 실행 파일 옆의 `ResetCast.ini`에 저장됩니다. 파일을 직접 수정하기 전에 앱을 종료하세요. 알림 이력과 로그는 `%LOCALAPPDATA%\ResetCast`에 저장됩니다.

```ini
Size=100
TopMost=true
PetMode=false
ChannelSeconds=15
IdlePlay=true
ClockMode=rotate
Sound=true
WindowsNotifications=true
ForecastAlerts=true
ForecastThreshold=70
CodexKeepAlive=false
UpdateCheck=true
```

- `ClockMode`는 `rotate`(순환), `fixed`(고정), `off`(끄기)입니다. `ChannelSeconds=0`은 자동 전환을 끄고 `IdlePlay=false`는 대기 동작을 끕니다.
- `Size`에는 `75`, `100`, `150`을 지정할 수 있습니다.
- `CodexPath`에는 신뢰할 수 있는 Codex CLI 실행 파일의 절대 경로를 지정할 수 있습니다.
- 기본적으로 개인 한도 조회가 끝나면 CLI 자식 프로세스도 종료합니다. `CodexKeepAlive=true`로 설정하면 연결을 계속 유지합니다.
- `UpdateCheck=false`로 설정하면 새 릴리스 자동 확인을 끕니다. **ResetCast 정보 → 업데이트 확인**은 계속 사용할 수 있습니다.

<a id="optional"></a>

<details>
<summary><b>선택형 네트워크 기능</b>　날씨, 직접 조회, 휴대폰 알림은 기본으로 꺼져 있습니다</summary>

| 기능 | 사용법 |
| --- | --- |
| 날씨 | 도시를 선택하면 시계가 보일 때 [Open-Meteo](https://open-meteo.com/)에서 15분 간격으로 갱신합니다. [무료 서비스](https://open-meteo.com/en/pricing)는 비상업용입니다. **탁상시계 → 날씨 끄기**로 저장한 지역을 지웁니다. |
| 개인 한도 보조 조회 | `WhamFallback=true`로 켭니다. CLI 조회에 실패했을 때만 로컬 인증 파일의 토큰으로 비공개 API를 조회합니다. |
| 휴대폰 알림 | ntfy 앱에서 길고 무작위인 주제를 구독한 뒤, `Ntfy=true`와 `NtfyTopic=구독한주제`를 각각 한 줄에 적습니다. 주제는 영문, 숫자, `_`, `-`로 최대 64자입니다. |

**ntfy.sh의 주제를 아는 사람은 누구나 알림을 볼 수 있습니다.** 공개 예보, 예고, 확정 소식만 전송합니다. 기능을 켜기 전에 [SECURITY.md](SECURITY.md)를 확인하세요.

</details>

<a id="updates"></a>

## 🔄 업데이트

TV나 트레이 아이콘을 우클릭하고 **ResetCast 정보 → 업데이트 확인**을 선택하세요. 정보창에서 현재 버전을 확인하거나 GitHub 저장소를 열 수도 있습니다.

<p align="center"><img src="brand/about-ko.png" width="380" alt="ResetCast 정보창의 버전, GitHub 링크와 업데이트 확인 버튼"></p>

실행 1분 뒤와 그 뒤 하루마다 GitHub에서 새 릴리스를 확인합니다. 새 버전이 있으면 TV 모양 창에 버전과 변경 사항을 보여 줍니다. 자동 확인으로 나타난 창은 사용 중인 앱의 포커스를 가져가지 않습니다.

<p align="center">
  <img src="brand/update-ko.png" width="760" alt="업데이트 창: 새 버전 안내와 파일 교체 진행 화면">
  <br>
  <sub>1.0.1에서 1.0.2로 업데이트할 때의 새 버전 안내와 파일 교체 화면입니다.</sub>
</p>

**지금 업데이트**를 누르면 네 단계를 거치며, 진행 막대 아래의 표시등으로 현재 단계를 보여 줍니다.

| 단계 | 하는 일 |
| --- | --- |
| **받기** | 현재 파일 옆에 새 `ResetCast.exe`를 받습니다. 이 단계에서 창을 닫으면 업데이트가 취소됩니다. |
| **확인** | GitHub가 공개한 크기·SHA-256과 일치하고, 제품명과 버전이 릴리스와 같을 때만 다음 단계로 넘어갑니다. |
| **교체** | 실행 중인 파일의 이름을 `ResetCast.exe.old`로 바꾸고 그 자리에 새 파일을 넣습니다. `ResetCast.ini`, 알림 이력과 TV 위치는 그대로 유지됩니다. |
| **재시작** | 새 버전을 실행합니다. 새 TV가 나타나면 이전 버전이 종료되면서 `.old` 파일을 지우고, 화면에 1분 동안 `UPDATED`를 표시합니다. 30초 안에 나타나지 않으면 이전 파일로 되돌립니다. |

- **나중에**를 누르면 다음 날 다시 알려 줍니다. 우클릭 메뉴의 **ResetCast 정보 → 업데이트 확인**으로 바로 확인할 수도 있습니다.
- GitHub에는 앱 이름과 버전만 보냅니다. 자동 확인을 끄려면 [설정](#settings)에서 `UpdateCheck=false`로 지정합니다.
- 실행 폴더에 쓸 수 없으면 **직접 받기**를 눌러 릴리스 페이지에서 받은 파일로 직접 교체하세요.
- 자동 복구가 실패하면 앱을 종료한 뒤 `ResetCast.exe.old`를 별도 폴더로 복사하고, 이름을 `ResetCast.exe`로 바꿔 실행하세요.

<a id="pet"></a>

## 🐾 펫 모드

TV는 가끔 별을 따라 눈을 움직이거나, 졸거나, 흥얼거리거나, 돋보기로 화면을 살핍니다. 우클릭으로 **펫 모드**를 켜면 TV가 작아지며 팔다리가 생겨 제자리에서 뛰어놀기도 합니다. 마우스를 올리면 손을 흔들고, 클릭하면 수치를 보여 줍니다. 알림이나 오류가 생기면 자동으로 정보 화면이 열립니다.

**펫 패키지 저장…**을 선택하면 [9가지 동작](brand/pets/resetcast)이 담긴 `ResetCast-Pet.zip`을 만듭니다. 압축을 풀어 호환 클라이언트에서 `pet.json`과 투명 PNG 시트를 함께 사용하세요. 사용법은 [공식 펫 안내](https://learn.chatgpt.com/docs/pets)에서 확인할 수 있습니다.

<details>
<summary><b>스프라이트 시트 보기</b>　동작 9가지</summary>

<img src="brand/pets/resetcast/spritesheet.png" width="480" alt="TV 캐릭터의 동작 9가지를 한 줄씩 담은 ResetCast 펫 스프라이트 시트">

</details>

<a id="build"></a>

## 🛠️ 소스에서 빌드

Windows에서 .NET SDK 8 이상, .NET Framework 4.8 SDK와 타기팅 팩, Visual Studio의 **C++를 사용한 데스크톱 개발** 도구(MSVC x86, Windows SDK)를 준비합니다. 저장소 루트에서 PowerShell로 실행합니다.

```powershell
.\tools\verify.ps1
.\dist\ResetCast.exe
```

스크립트는 C# 위젯과 .NET 설치 안내용 Windows 시작 코드를 하나로 묶고 [docs/fixtures](docs/fixtures)의 샘플로 `--selftest`와 시나리오 검사를 실행합니다. 실행에는 `dist\ResetCast.exe` 하나만 필요합니다.

<a id="faq"></a>

## ❓ 자주 묻는 질문

<details>
<summary><b>숨긴 TV를 다시 보려면 어떻게 하나요?</b></summary>

작업 표시줄의 알림 영역에서 ResetCast 아이콘을 클릭하세요. 아이콘을 찾기 어렵다면 `ResetCast.exe`를 다시 실행해도 됩니다. 실행 중인 TV가 원래 위치에 나타납니다. **종료**를 선택하면 한도 조회와 알림도 멈추며, 다음 실행 때는 TV가 보입니다.

</details>

<details>
<summary><b>예보가 90%까지 올랐는데 아무 일도 없었어요.</b></summary>

예보는 확률이며 공지가 아닙니다. ResetCast는 24시간 확률이 기준값(기본 70%) 이상이면 주기마다 한 번 알리고, **LANDED**는 데이터로 확인된 뒤에만 표시합니다.

</details>

<details>
<summary><b>LANDED가 떴는데 내 사용률은 그대로예요.</b></summary>

전체 리셋이 계정마다 반영되는 시점은 다를 수 있습니다. **LANDED** 뒤에 ResetCast가 내 한도를 다시 읽고, 화면 아래쪽에 변화를 표시합니다. **REFILL**은 사용률이 실제로 내려간 창에만 나타납니다. 10분 동안 감소를 확인하지 못하면 해당 창은 미확인으로 표시합니다.

</details>

<details>
<summary><b>내 한도가 표시되지 않아요.</b></summary>

Codex CLI에 로그인하고, 터미널에서 `codex`가 실행되는지 확인하세요. CLI가 일반적이지 않은 위치에 있다면 `CodexPath`에 절대 경로를 지정합니다. CLI가 없어도 전체 리셋 신호는 계속 받을 수 있습니다.

</details>

<details>
<summary><b>숫자 옆의 <code>*</code>는 무슨 뜻인가요?</b></summary>

최근 조회에 실패했거나 자료가 오래되어, 마지막으로 확인한 값을 그대로 보여 준다는 뜻입니다. ResetCast는 스스로 다시 조회하며, 절전 복귀나 네트워크 복구 직후에도 다시 확인합니다.

</details>

<details>
<summary><b>ResetCast가 Codex 토큰을 읽나요?</b></summary>

기본 설정에서는 읽지 않습니다. 인증은 Codex CLI가 담당합니다. `WhamFallback=true`로 설정했고 CLI 조회에 실패한 경우에만 로컬 토큰을 읽습니다. 자세한 내용은 [SECURITY.md](SECURITY.md)를 확인하세요.

</details>

<details>
<summary><b>codex-reset.com에 얼마나 자주 요청하나요?</b></summary>

1분에 한 번을 넘지 않습니다. 리셋 가능성이 높은 시간대에만 조회 간격을 줄이고, 오류가 나면 간격을 늘립니다. 그래서 평소에는 사이트의 요청 한도보다 훨씬 적게 요청합니다.

</details>

<details>
<summary><b>Windows에서 SmartScreen 경고가 나와요.</b></summary>

실행 파일에 아직 코드 서명이 없어서 경고가 나올 수 있습니다. [공식 릴리스](https://github.com/deuxdoom/ResetCast/releases)에서 받은 파일인지, SHA-256 값이 `SHA256SUMS.txt`와 같은지 확인하세요.

</details>

<details>
<summary><b>프로그램을 지우려면 어떻게 하나요?</b></summary>

먼저 메뉴에서 **Windows 시작 시 실행**을 끄고 **종료**를 선택하세요. 그다음 `ResetCast.exe`와 `ResetCast.ini`를 지우고, 알림 이력이 필요 없다면 `%LOCALAPPDATA%\ResetCast` 폴더도 지웁니다.

</details>

<a id="support"></a>

## 🤝 문의 및 지원

[버그 제보와 기능 제안](https://github.com/deuxdoom/ResetCast/issues) · [변경 이력](changelog.md) · [보안 정책](SECURITY.md) · [공식 홈페이지](https://deuxdoom.github.io/ResetCast/?lang=ko)

Windows 버전, ResetCast 버전, TV에 표시된 화면을 함께 알려 주시면 원인을 찾는 데 도움이 됩니다. 토큰, 계정 ID, 개인 경로는 빼고 보내 주세요.

<a id="license"></a>

## 📜 라이선스 및 저작권

**Copyright © 2026 deuxdoom and ResetCast contributors.**

| 항목 | 내용 |
| --- | --- |
| 라이선스 | 오픈 소스 · [MIT](LICENSE) |
| 이용 | 상업적 이용을 포함해 무료로 사용, 복제, 수정, 배포할 수 있습니다. |
| 고지 | 사본에 저작권 표시와 라이선스 전문을 유지해야 합니다. |
| 보증 | 소프트웨어는 어떠한 보증 없이 있는 그대로 제공됩니다. |

| 출처 | 내용 |
| --- | --- |
| 전체 리셋 공지, 예보, 서비스 상태 | [codex-reset.com](https://codex-reset.com/) (화면에 `DATA: CODEX-RESET.COM` 표시) |
| 대체 발표 시각 | [OpenTheRank](https://opentherank.com/codex-reset/). `OTR REPORT`는 참고용이며, 이 정보만으로 리셋을 확정하지 않습니다. |
| 개인 한도 | 로컬에 설치된 Codex CLI |
| 확정음 | Fupi의 [“Win Jingle”](https://opengameart.org/content/win-jingle)(CC0) 마지막 네 음을 편곡했습니다. |
| 한글 픽셀 글자 | [Galmuri](https://github.com/quiple/galmuri)(SIL OFL 1.1)의 일부 글자 |
| 메뉴 아이콘 | Microsoft [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons)(MIT) |
| 날씨와 도시 정보 | [Open-Meteo](https://open-meteo.com/)와 [GeoNames](https://www.geonames.org/) |

자세한 내용은 [NOTICE](NOTICE)를, 데이터 흐름과 저장 위치는 [SECURITY.md](SECURITY.md)를 확인하세요.

ResetCast는 독립 프로젝트이며, OpenAI와 제휴하거나 OpenAI의 공식 승인을 받은 제품이 아닙니다. "Codex"는 OpenAI의 상표입니다.

<p align="center"><a href="#top">↑ 맨 위로</a></p>
