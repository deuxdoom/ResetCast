# 보안과 데이터 흐름 / Security and data flow

## 기본 동작

- 글로벌 데이터는 HTTPS로 `codex-reset.com`에 요청합니다. 앱 이름과 버전을 보내며, 개인 한도나 계정 정보를 이 사이트에 보내지 않습니다.
- 개인 한도는 로컬 `codex app-server`에 표준 입출력으로 요청합니다. 인증은 Codex CLI가 담당합니다. 기본 동작에서 ResetCast는 `~/.codex/auth.json`을 읽지 않습니다. 크레딧을 소비하는 요청을 보내지 않습니다.
- `CodexPath` 설정, npm 네이티브 실행 파일, PATH의 `codex.exe`와 `codex.cmd` 순으로 탐색합니다. 포터블 설정이나 PATH를 다른 사람이 바꿀 수 있는 위치에서 실행하지 마세요.
- 비공개 `wham` API에 직접 연결하는 기능은 기본 경로에 포함되지 않습니다. 이 API에는 계정 토큰이 필요합니다. 설정 파일, 로그 또는 이슈에 토큰을 붙여넣지 마세요.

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

By default, ResetCast queries the public forecast service over HTTPS and reads personal limits through the locally installed Codex CLI. The CLI handles authentication. ResetCast does not read your Codex credentials in this mode and never requests credit consumption. Direct access to the private wham API would require a token and is disabled by default. Do not put tokens in INI files or issue reports.

Keep executable search paths and the portable folder trusted. A blank `ResetCast.ini` beside the executable enables portable storage. Local state can include alert and credit identifiers. Logs may contain the first public watch sample. Share only the executable. Disable startup from the menu before removal. Use private vulnerability reporting where available and redact identifiers and credentials.
