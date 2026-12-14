<p align="center">
  <img src="brand/hero.png" width="420" alt="로딩 바를 띄운 작은 파란색 레트로 TV, ResetCast">
</p>

<h1 align="center">ResetCast</h1>

<p align="center">
  <b>리셋 예보를 방송하는 작은 데스크톱 TV</b><br>
  Codex 사용 한도가 리셋되는 시점을 Windows 바탕화면의 작은 레트로 TV로 알려 주고,<br>
  <i>내</i> 한도가 실제로 돌아왔는지도 다시 확인합니다.
</p>

<p align="center">
  <a href="https://github.com/deuxdoom/ResetCast/releases"><b>내려받기</b></a> ·
  <a href="https://deuxdoom.github.io/ResetCast/?lang=ko">소개 페이지</a> ·
  <a href="README.md">English</a>
</p>

<p align="center">
  <img alt="Windows 10 1903 이상과 Windows 11" src="https://img.shields.io/badge/Windows-10%201903%2B%20%7C%2011-4C8DDB">
  <img alt="약 100KB 단일 exe" src="https://img.shields.io/badge/single%20exe-~100%20KB-13233B">
  <img alt="외부 의존성 0개" src="https://img.shields.io/badge/dependencies-0-2E9E6A">
  <img alt="MIT 라이선스" src="https://img.shields.io/badge/license-MIT-F2642D">
</p>

## 왜 ResetCast인가요?

전체 리셋 공지가 나왔더라도 내 계정에는 아직 반영되지 않았을 수 있습니다. ResetCast는 공개 리셋 신호와 내 5시간·주간 한도를 작은 화면 하나에 함께 표시합니다. 리셋이 확정되면 내 한도를 다시 조회하고, 사용률이 실제로 내려간 창을 화면과 툴팁에 보여 줍니다.

예보, 예고, 확정은 각각 다른 화면과 소리로 구분합니다. 그래서 확률을 확정된 사실로 오해하지 않도록 돕습니다.

![실제 렌더러로 그린 여섯 가지 TV 화면. 표시된 수치는 예시입니다.](brand/widget.png)

## 화면 읽기

| 화면 | 의미 |
|---|---|
| **ON AIR** | 다음 개인 리셋까지 시간이 얼마나 지났는지 보여 줍니다. 실제 사용률은 마우스를 올려 확인합니다. |
| **FORECAST** | 24시간 안에 리셋될 확률입니다. 기본 설정에서는 70% 이상일 때 주기마다 한 번 알립니다. |
| **WATCH** | 예고된 리셋 시간대까지 카운트다운합니다. 예고된 시각이 없으면 `--:--`로 표시합니다. |
| **LANDED** | 전체 리셋이 확인됐습니다. 화면 아래쪽에 내 사용률 변화를 표시합니다. 클릭하면 닫힙니다. |
| **REFILL** | 내 사용률이 실제로 내려갔습니다. 바가 가득 찬 것은 확인 과정이 끝났다는 뜻이며, 한도가 100% 남았다는 뜻은 아닙니다. |
| **NO SIGNAL** | 보고할 데이터가 없습니다. `*`는 자료가 오래됐거나 최근 조회에 실패한 값을 뜻합니다. |

LED 세 개는 왼쪽부터 전체 리셋 신호, 5시간 창, 주간 창을 나타냅니다.

> [!IMPORTANT]
> 예보 확률이나 카운트다운이 0에 도달한 것만으로는 확정 알림을 보내지 않습니다. 확정은 항상 새로 받은 데이터로 판단합니다.

개인 한도는 각 창의 예정된 리셋 시각으로부터 20초 뒤에 다시 조회합니다. 사용률이 아직 내려가지 않았으면 30초, 60초, 120초 간격으로 다시 확인하고, 이후에는 120초마다 확인합니다. 10분 동안 감소를 확인하지 못하면 알림을 보내지 않고 미확인으로 표시합니다.

## 특징

- **약 100KB, 파일 하나.** 설치 과정과 외부 패키지가 없습니다. Windows 10 1903 이상과 Windows 11에 기본으로 포함된 .NET Framework 4.8에서 실행됩니다.
- **전체와 개인 한도를 한 화면에.** 마우스를 올리면 창별로 정확한 현지 시각, 사용률, 마지막 확인 시각을 볼 수 있습니다.
- **중복 알림 없음.** 보낸 알림을 기록하므로, 앱을 다시 시작하거나 절전에서 복귀해도 지난 소식을 다시 알리지 않습니다. 처음 실행하기 전에 일어난 리셋은 기준값으로만 저장합니다.
- **안정적인 복구.** 절전 복귀, 시계 변경, 네트워크 복구 직후에 다시 조회합니다. 조회에 실패하면 마지막 값에 `*`를 붙여 그대로 표시합니다.
- **기본은 개인정보 보호.** 개인 한도는 로컬 Codex CLI로 조회합니다. 기본판은 인증 정보를 읽지 않으며, 사용량이나 계정 정보를 외부 사이트에 보내지 않습니다.
- **출처를 배려하는 조회.** codex-reset.com에는 1분에 한 번을 넘지 않게 요청합니다. `429`와 `5xx` 오류가 나면 간격을 늘리고 `Retry-After`를 따르며, 화면에 출처를 표시합니다.
- **칩튠 알림.** 짧은 합성 효과음 두 가지와 Windows 알림을 제공하며, 각각 끌 수 있습니다.

## 설치

1. [릴리스](https://github.com/deuxdoom/ResetCast/releases)에서 `ResetCast.exe`를 내려받습니다. 아직 공개된 릴리스가 없다면 [소스에서 빌드](#소스에서-빌드)합니다.
2. `Get-FileHash .\ResetCast.exe -Algorithm SHA256`의 결과를 같은 버전의 `SHA256SUMS.txt`와 비교합니다. 아직 코드 서명이 없어서 처음 실행할 때 SmartScreen 경고가 나올 수 있습니다.
3. 원하는 폴더에 두고 실행합니다. 내 한도를 보려면 [Codex CLI](https://developers.openai.com/codex/cli/)에 로그인해 둡니다. CLI가 없어도 전체 리셋 신호는 받을 수 있습니다.

## 조작

| 조작 | 결과 |
|---|---|
| **드래그** | TV를 옮깁니다. 화면 가장자리에 붙고, 모니터마다 위치를 기억합니다. |
| **클릭** | ON AIR, FORECAST, 남은 한도 화면을 차례로 전환하고, 30초가 지나면 기본 화면으로 돌아옵니다. 전체 리셋 화면에서는 바닥글이 [데이터 출처](https://codex-reset.com/)를 엽니다. |
| **더블클릭** 또는 **F5** | 즉시 새로고침합니다. 전체 리셋 정보는 서버가 정한 요청 간격을 지켜서 조회합니다. |
| **우클릭** | 크기, 항상 위, 효과음, Windows 알림, 예보 기준, 시작 등록을 바꾸거나 종료합니다. 트레이 아이콘에서도 같은 메뉴를 사용할 수 있습니다. |
| **알림 설정 → 예고음 듣기 / 확정음 듣기** | 예고음과 확정음을 미리 들어 봅니다. 실제 알림은 발생하지 않으며 알림 이력도 바뀌지 않습니다. |

## 설정

설정은 `%APPDATA%\ResetCast\settings.ini`에 저장됩니다. 파일을 수정하기 전에 앱을 먼저 종료하세요.

```ini
Size=100
TopMost=true
Sound=true
WindowsNotifications=true
ForecastAlerts=true
ForecastThreshold=70
CodexKeepAlive=false
```

- `Size`에는 `75`, `100`, `150`을 지정할 수 있습니다.
- `CodexPath`에는 신뢰할 수 있는 Codex CLI 실행 파일의 절대 경로를 지정할 수 있습니다.
- 기본적으로 개인 한도 조회가 끝나면 CLI 자식 프로세스도 종료합니다. `CodexKeepAlive=true`로 설정하면 연결을 계속 유지합니다.
- 실행 파일 옆에 빈 `ResetCast.ini`를 만들고 다시 실행하면 포터블 모드로 동작합니다. 이때 설정, 상태, 로그를 모두 그 폴더에 저장합니다.

## 확장판

`ResetCast-Extras.exe`도 단독으로 실행됩니다. 기본판과 설정을 공유하므로 둘 중 하나만 실행하세요. 확장판은 `SHA256SUMS-Extras.txt`로 확인합니다.

| 기능 | 사용법 |
|---|---|
| [한글 TV 제목](brand/widget-ko.png) | 한국어 Windows에서 기본으로 켜집니다. 우클릭 메뉴의 **한글 화면 제목** 또는 `KoreanScreen=true`로 바꿉니다. |
| 개인 한도 보조 조회 | `WhamFallback=true`로 켭니다. CLI 조회에 실패했을 때만 로컬 인증 파일의 토큰으로 비공개 API를 조회합니다. |
| 휴대폰 알림 | ntfy 앱에서 길고 무작위인 주제를 구독한 뒤, `Ntfy=true`와 `NtfyTopic=구독한주제`를 각각 한 줄에 적습니다. 주제는 영문, 숫자, `_`, `-`로 최대 64자입니다. |

두 네트워크 기능은 각각 기본으로 꺼져 있습니다. **ntfy.sh의 주제를 아는 사람은 누구나 알림을 볼 수 있습니다.** 공개 예보, 예고, 확정 소식만 전송합니다. 기능을 켜기 전에 [SECURITY.md](SECURITY.md)를 확인하세요.

## 데스크톱 펫

[ResetCast 펫](brand/pets/resetcast)은 TV에 표정을 더한 캐릭터이며, 동작이 9가지입니다. `ResetCast-Pet.zip`을 풀고, 호환되는 클라이언트에서 `pet.json`과 투명 PNG 시트를 함께 사용합니다. 자세한 내용은 [공식 펫 안내](https://learn.chatgpt.com/docs/pets)를 참고하세요. 펫은 작업 상태에 반응하며, 실시간 한도 정보는 Windows 위젯이 담당합니다.

## 소스에서 빌드

Windows, .NET SDK 8 이상, .NET Framework 4.8 Targeting Pack이 필요합니다. 저장소 루트에서 PowerShell로 실행합니다.

```powershell
.\tools\verify.ps1            # 기본판 빌드, 자체 검사, 체크섬 생성
.\tools\verify.ps1 -Extras    # 확장판 빌드
.\bin\verified\release\ResetCast.exe
```

검증 스크립트는 [docs/fixtures](docs/fixtures)의 샘플로 `--selftest`와 시나리오 검사를 실행합니다. 기본판을 검증한 뒤 `bin\verified\ResetCast-Preview.html`을 열면 펫의 9가지 동작과 두 가지 알림음을 오프라인으로 확인할 수 있습니다.

## 데이터 출처와 저작권 표기

- 전체 리셋 공지, 예보, 서비스 상태는 [codex-reset.com](https://codex-reset.com/)에서 가져옵니다. 이 데이터를 보여 주는 화면에는 `DATA: CODEX-RESET.COM`을 표시합니다.
- 30분 동안 새 데이터를 받지 못하면 [OpenTheRank](https://opentherank.com/codex-reset/)의 마지막 발표 시각을 15분마다 확인합니다. `OTR REPORT`는 참고용이며, 이 정보만으로 확정 알림을 보내지 않습니다.
- 개인 한도는 로컬에 설치된 Codex CLI로 조회합니다.
- 확정음의 마지막 네 음은 Fupi의 [“Win Jingle”](https://opengameart.org/content/win-jingle)(CC0)을 편곡했습니다. 확장판에는 [Galmuri](https://github.com/quiple/galmuri)(OFL 1.1)의 일부 글자가 포함되어 있습니다.

자세한 내용은 [NOTICE](NOTICE)를, 데이터 흐름과 저장 위치는 [SECURITY.md](SECURITY.md)를 확인하세요.

## 라이선스

[MIT](LICENSE) 라이선스로 배포합니다. ResetCast는 독립 프로젝트이며, OpenAI와 제휴하거나 OpenAI의 공식 승인을 받은 제품이 아닙니다. "Codex"는 OpenAI의 상표입니다.
