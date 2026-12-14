# ResetCast

<p align="center"><img src="brand/hero.png" width="400" alt="ResetCast retro TV"></p>

**Codex 사용 한도 리셋을 알려 주는 Windows 위젯** · [English](#english)

전체 리셋 공지가 떠도 내 계정에는 아직 반영되지 않았을 수 있습니다. ResetCast는 공지를 받으면 내 5시간·주간 한도를 다시 조회하고, 사용률이 내려간 창을 TV 화면과 툴팁에 표시합니다. 리셋 일정을 예측할 때와 실제 리셋이 확인됐을 때는 화면과 소리가 다릅니다.

![실제 렌더러로 그린 여섯 가지 TV 화면. 표시된 수치는 예시입니다.](brand/widget.png)

## 설치

Windows 10 1903 이상 또는 Windows 11에서 실행합니다. .NET Framework 4.8을 사용합니다.

1. [릴리스](https://github.com/deuxdoom/ResetCast/releases)에 공개된 버전이 있으면 `ResetCast.exe`를 내려받습니다. 첫 공개 전에는 아래 빌드 절차를 사용하세요.
2. `Get-FileHash .\ResetCast.exe -Algorithm SHA256`의 결과를 같은 버전의 `SHA256SUMS.txt`와 비교합니다. 현재 빌드는 서명되지 않았습니다.
3. 실행 파일을 원하는 폴더에 두고 엽니다. 개인 한도를 보려면 [Codex CLI](https://developers.openai.com/codex/cli/)에 로그인해 두세요. CLI가 없어도 글로벌 신호는 받을 수 있습니다.

## 화면 읽기

| 화면 | 의미 |
|---|---|
| ON AIR | 다음 개인 리셋까지 **시간이 얼마나 지났는지** 보여 줍니다. 실제 사용률은 마우스를 올려 확인합니다. |
| FORECAST | 24시간 리셋 확률입니다. 기본 알림은 70% 이상, 주기당 한 번입니다. |
| WATCH | 예고 시간대까지의 카운트다운입니다. 시각이 없으면 `--:--`로 표시합니다. |
| LANDED | 전체 리셋이 확인됐습니다. 바닥글에 내 사용률 변화가 표시됩니다. 클릭하면 닫힙니다. |
| REFILL | 내 한도 사용률이 실제로 내려갔습니다. 100% 표시는 확인 과정의 완료를 뜻합니다. |
| NO SIGNAL | 보고할 데이터가 없습니다. 이전 값에 붙은 `*`는 최신 조회 실패 또는 오래된 자료를 뜻합니다. |

LED는 왼쪽부터 글로벌, 5시간, 주간 순입니다. 개인 리셋 시각 20초 뒤에 재조회하고 최대 10분 동안 확인합니다. 감소가 확인되지 않으면 미확인으로 표시합니다.

[codex-reset.com](https://codex-reset.com/)에서 30분 동안 새 공지나 예보 데이터를 받지 못하면 [OpenTheRank](https://opentherank.com/codex-reset/)의 마지막 발표 시각을 15분마다 확인합니다. `OTR REPORT`는 참고용 현지 시각입니다. 이 정보만으로 확정 알림을 보내지 않습니다.

## 조작과 설정

- **드래그**로 이동합니다. 화면 가장자리에 붙고 모니터별로 위치를 기억합니다.
- **클릭**으로 기본 화면, 예보, 남은 한도를 순환합니다. 글로벌 화면의 바닥글은 [데이터 출처](https://codex-reset.com/)를 엽니다.
- **더블클릭 또는 F5**로 새로고침합니다. 글로벌 요청은 서버의 요청 간격을 지킵니다.
- **우클릭**으로 크기·항상 위·효과음·Windows 알림·예보 기준·시작 등록을 바꾸거나 종료합니다.
- **알림 설정 → 예고음 듣기 / 확정음 듣기**에서 짧은 두 음과 이어지는 완료 멜로디를 들어볼 수 있습니다. 실제 알림이 발생하지 않으며 알림 이력도 바뀌지 않습니다.

설정은 `%APPDATA%\ResetCast\settings.ini`에 저장됩니다. 실행 파일 옆에 빈 `ResetCast.ini`를 만들고 다시 열면 해당 폴더에 설정과 상태를 저장합니다. 다음은 설정 예시입니다.

```ini
Size=100
TopMost=true
Sound=true
WindowsNotifications=true
ForecastAlerts=true
ForecastThreshold=70
CodexKeepAlive=false
```

`CodexPath`에 신뢰할 수 있는 CLI 실행 파일의 절대 경로를 지정할 수 있습니다. 기본적으로 개인 한도 조회가 끝나면 자식 프로세스도 종료합니다. `CodexKeepAlive=true`는 상시 연결을 유지합니다.

## 확장판

`ResetCast-Extras.exe`도 단독으로 실행됩니다. 두 버전은 설정을 공유하므로 실행 중인 버전을 종료한 뒤 하나만 실행하세요. 확장판은 `SHA256SUMS-Extras.txt`로 확인합니다.

| 기능 | 사용법 |
|---|---|
| [한글 TV 제목](brand/widget-ko.png) | 한국어 Windows에서 기본으로 켜집니다. 우클릭 메뉴의 **한글 화면 제목** 또는 `KoreanScreen=true`로 바꿉니다. |
| 개인 한도 보조 조회 | `WhamFallback=true`로 켭니다. CLI 조회 실패 시 로컬 인증 파일의 토큰으로 비공개 API를 조회합니다. |
| 휴대폰 알림 | ntfy 앱에서 길고 무작위인 주제를 구독하고 `Ntfy=true`와 `NtfyTopic=구독한주제`를 각각 한 줄에 적습니다. 실제 주제는 영문·숫자·밑줄·하이픈으로 최대 64자입니다. |

보조 조회와 휴대폰 알림은 각각 기본으로 꺼져 있습니다. 설정 파일을 수정할 때는 앱을 먼저 종료하세요. **ntfy.sh의 주제를 아는 사람은 알림을 볼 수 있습니다.** 공개 예보·예고·확정만 전송합니다. [인증 파일과 전송 범위](SECURITY.md)를 확인하세요.

## 데스크톱 펫 / Desktop pet

[ResetCast 펫](brand/pets/resetcast)은 TV에 표정을 더한 9가지 동작의 캐릭터입니다. `ResetCast-Pet.zip`을 풀고 호환 클라이언트에서 `pet.json`과 투명 PNG 시트를 함께 사용합니다. [공식 펫 안내](https://learn.chatgpt.com/docs/pets)를 참고하세요. 펫은 작업 상태에 반응하며 사용량 조회와 알림은 Windows 위젯이 담당합니다.

The [optional pet](brand/pets/resetcast) includes a manifest and a transparent 8×9 sprite sheet. Compatible clients drive its animations. Run the Windows widget for live quota data.

## 빌드 / Build

Windows, .NET SDK 8 이상, .NET Framework 4.8 Targeting Pack이 필요합니다. 저장소 루트에서 PowerShell로 실행합니다.

```powershell
.\tools\verify.ps1
.\tools\verify.ps1 -Extras
.\bin\verified\release\ResetCast.exe
```

검증 스크립트는 저장소의 샘플로 `--selftest`와 시나리오 검사를 실행합니다. 배포에는 exe 하나만 필요합니다. [보안과 저장 위치](SECURITY.md) · [출처](NOTICE) · [MIT 라이선스](LICENSE)

기본판 검증 후 `bin\verified\ResetCast-Preview.html`을 열면 펫의 9가지 동작과 실제 알림음 두 종류를 오프라인으로 확인할 수 있습니다. 반복을 끄면 버튼을 누를 때 선택한 동작을 한 번 보여 줍니다.

## English

ResetCast is a small Windows desktop TV for Codex usage limits. When a global reset lands, it rechecks your personal limits and shows which usage percentages actually dropped. A forecast or a countdown reaching zero never triggers a confirmed refill.

**Install.** On Windows 10 1903 or later with .NET Framework 4.8, download `ResetCast.exe` from [Releases](https://github.com/deuxdoom/ResetCast/releases) when available, or follow [Build](#빌드--build). Compare its SHA-256 hash with the release checksum. Current builds are unsigned. Sign in to Codex CLI for personal limits. Global signals work without it.

**Use.** Drag to move and snap. Click to cycle through elapsed time, 24-hour forecast and remaining limits. Hover for exact local times and usage. Double-click or press F5 to refresh. Right-click the TV or tray icon to change size, notifications, sound, startup and pinning, or to quit. Preview both chimes under Notifications. The three lights represent global signals, the 5-hour window and the weekly window.

**Signals.** Forecast alerts default to once per cycle at 70%. WATCH is an announcement. LANDED confirms a global reset. REFILL requires a measured drop in your own usage after the scheduled time. The full bar marks confirmation. Your remaining quota can still be below 100%. An asterisk marks a stale value. See [security and storage](SECURITY.md) for configuration and portable mode.

**Extras.** Run either standalone executable at a time. The optional `ResetCast-Extras.exe` shares the same settings, supports Korean TV titles and uses `SHA256SUMS-Extras.txt`. Set `WhamFallback=true` to allow direct account queries if CLI reads fail. Set `Ntfy=true` and `NtfyTopic` to a long random topic subscribed to on ntfy.sh for public reset alerts. Both network options are disabled by default. Anyone who knows the topic can read these notifications.

Global data comes from [codex-reset.com](https://codex-reset.com/). After 30 minutes without fresh data, the widget checks [OpenTheRank](https://opentherank.com/codex-reset/) every 15 minutes for a reference timestamp only. Personal limits come from the local Codex CLI by default. ResetCast is an independent project and is not affiliated with or endorsed by OpenAI.

ResetCast는 독립 프로젝트이며 OpenAI와 제휴하거나 OpenAI의 공식 승인을 받은 제품이 아닙니다.
