# 보안과 데이터 흐름 / Security and data flow

## 기본 동작

- 글로벌 데이터는 HTTPS로 `codex-reset.com`에 요청합니다. 30분간 최신 공지·예보를 받지 못하면 `opentherank.com/codex-reset/`에서 발표 시각을 조회합니다. 앱 이름과 버전을 보내며, 개인 한도나 계정 정보를 이 사이트들에 보내지 않습니다.
- 개인 한도는 로컬 `codex app-server`에 표준 입출력으로 요청합니다. 인증은 Codex CLI가 담당합니다. 기본 동작에서 ResetCast는 `~/.codex/auth.json`을 읽지 않습니다. 크레딧을 소비하는 요청을 보내지 않습니다.
- `CodexPath` 설정, npm 네이티브 실행 파일, PATH의 `codex.exe`와 `codex.cmd` 순으로 탐색합니다. 포터블 설정이나 PATH를 다른 사람이 바꿀 수 있는 위치에서 실행하지 마세요.

## 확장판에서만 선택할 수 있는 네트워크 기능

다음 옵션은 각각 기본으로 꺼져 있습니다. 두 버전이 설정 파일을 공유하므로 확장판을 실행하기 전에 설정과 폴더 권한을 확인하세요.

- `WhamFallback=true`이면 CLI로 한도를 확인하지 못했을 때만 `CODEX_HOME\auth.json`(기본 `~/.codex/auth.json`)의 `tokens.access_token`을 읽습니다. HTTPS로 `chatgpt.com/backend-api/wham/` 아래 `usage`와 `rate-limit-reset-credits`에만 Bearer 헤더를 보냅니다. 리디렉션을 따르지 않습니다. 토큰을 기록·갱신하거나 크레딧을 사용하지 않습니다. 비공개 API는 변경될 수 있습니다. 설정 파일, 로그 또는 이슈에 토큰을 붙여넣지 마세요.
- `Ntfy=true`이고 유효한 `NtfyTopic`이 있으면 공개 예보·예고·확정 문구와 출처를 HTTPS로 `ntfy.sh`에 보냅니다. 개인 사용량·크레딧·부재 여부는 제외합니다. [ntfy의 공개 주제](https://docs.ntfy.sh/)는 이름을 아는 사람도 구독하거나 발송할 수 있습니다. 주제는 설정 파일에 평문으로 남습니다. 길고 무작위인 이름을 사용하고 설정 파일도 비공개로 관리하세요.

## 저장 위치

| 위치 | 내용 |
|---|---|
| `%APPDATA%\ResetCast\settings.ini` | 설정과 선택한 CLI 경로 |
| `%LOCALAPPDATA%\ResetCast\state.ini` | 최근 알림 키, 리셋·크레딧 상태와 창 위치. 키에 공지·크레딧 ID가 포함될 수 있습니다. |
| `%LOCALAPPDATA%\ResetCast\log.txt` | 오류 종류와 HTTP 상태. 새 형식의 공개 예고는 분석용 첫 응답이 포함될 수 있습니다. 256KiB에서 교체합니다. |

포터블 모드에서는 실행 파일 옆의 `ResetCast.ini`가 설정 파일이며 상태와 로그도 같은 폴더에 저장합니다. 이 폴더를 공유할 때는 실행 파일만 복사하세요. 사용자가 시작 시 실행을 선택하면 현재 계정의 Windows Run 키에 실행 경로가 등록됩니다. 삭제 전 메뉴에서 시작 등록을 끄세요.

## 보고

민감한 내용이 있으면 공개 이슈 대신 GitHub의 비공개 취약점 신고 기능을 사용할 수 있는지 먼저 확인하세요. 재현 절차와 버전을 포함하고 토큰, 개인 경로, 계정 ID와 원본 응답은 제거해 주세요.

## English

By default, ResetCast uses HTTPS for public data from codex-reset.com and for the OpenTheRank fallback after a 30-minute outage. The local Codex CLI handles account authentication. ResetCast does not read credentials in this mode and never requests credit consumption.

Both optional network features require the Extras build. With `WhamFallback=true`, a failed CLI read permits the app to read `tokens.access_token` from `auth.json` under `CODEX_HOME` (default `~/.codex`). The token goes only to the HTTPS usage and reset-credit endpoints under `chatgpt.com/backend-api/wham/`. The app neither follows redirects nor refreshes tokens. Never put tokens in INI files or issues. With `Ntfy=true` and a valid `NtfyTopic`, public reset signals go to ntfy.sh over HTTPS. Anyone who knows the public topic can subscribe or publish. The topic is stored in plain text. Keep it random and private.

Keep executable search paths and the portable folder trusted. A blank `ResetCast.ini` beside the executable enables portable storage. Local state can include alert and credit identifiers. Logs may contain the first public watch sample. Share only the executable. Disable startup from the menu before removal. Use private vulnerability reporting where available and redact identifiers and credentials.
