# ResetCast 리서치 노트

> 검증일: 2026-12-14. 이 문서의 내용은 실제 요청, 공식 스키마 생성, 로컬 실측으로 확인한 사실입니다.
> 구현 중에는 사이트와 저장소를 다시 조사하지 말고 이 문서와 `docs/fixtures/`를 기준으로 작업합니다.

## 1. 리셋의 세 종류

| 종류 | 성격 | 예측 가능성 | 데이터 소스 |
|---|---|---|---|
| **글로벌 리셋** | OpenAI의 Tibo(X `@thsottiaux`)가 발표하고 전체 사용자의 사용 한도를 초기화합니다. | 불가능합니다. 발표와 확률 예보만 존재합니다. | codex-reset.com API (§2) |
| **개인 창 리셋** | 계정마다 5시간 창과 주간 창이 있으며, 창이 끝나는 `resetsAt` 시각에 한도가 회복됩니다. | 결정적입니다. 초 단위로 정확합니다. | `codex app-server` (§4) |
| **적립 리셋 크레딧** | 원하는 시점에 직접 사용하는 리셋권입니다. 만료 시각이 있습니다. | 결정적입니다. | `codex app-server` (§4) |

ResetCast는 세 가지를 모두 하나의 TV 화면에 통합해서 보여 줍니다. 글로벌 리셋은 "예보·예고·확정" 단계로 알리고, 개인 창 리셋은 정확한 카운트다운과 사전 알림으로 알립니다.

## 2. 소스 A: codex-reset.com 공개 API (1차 글로벌 소스)

### 2.1 이용 조건 (`/developers` 페이지 원문 요약)

- 키, 가입, 요금이 필요 없습니다. CORS는 `*`입니다. **유일한 조건은 출처 표기입니다.**
- 데이터를 사람에게 보여 주는 앱은 **데이터가 표시되는 화면과 같은 화면에** `Data: codex-reset.com`을 표기하고 `https://codex-reset.com/`으로 연결해야 합니다. 별도 페이지에만 표기하면 인정되지 않습니다.
- 프로젝트 이름과 연락 경로를 담은 `User-Agent`를 보내야 합니다. 예: `ResetCast/0.1 (+https://github.com/<owner>/resetcast)`. 트래픽을 줄여야 할 때 익명 요청부터 차단됩니다.
- **폴링은 최대 1분에 1회입니다.** 응답은 약 1분마다 갱신되는 게시본이며 `Cache-Control: max-age=60`으로 제공됩니다. 429 응답을 받으면 `Retry-After`를 따릅니다.
- 문서화된 경로와 필드만 사용해야 합니다. 그 밖의 필드는 예고 없이 바뀔 수 있습니다. `/api/` 아래의 POST 경로는 사용하지 않습니다.
- 응답 헤더 `x-published-checked-at`, `x-published-expires-at`으로 게시본의 신선도를 확인할 수 있습니다.

### 2.2 엔드포인트 (실측 크기)

| 경로 | 크기 | 용도 | ResetCast 주기 |
|---|---|---|---|
| `GET /api/push/latest` | **253B** | 최신 Alert(⚠️ Watch 또는 ✅ Reset) 1건 | 기본 120초, HOT 모드 60초 |
| `GET /api/forecast` | 18KB | 24h/48h 확률, 신뢰도, `last_reset_at`, `official_signal`, `latest_alert`, 유력 시간대 | 15분, Alert 변경 시 즉시 |
| `GET /api/status` | 1.2KB | Codex 서비스 상태 (장애와 한도 소진을 구분하는 용도) | 10분 |
| `GET /api/health` | 작음 | 리셋 데이터 수집 체인의 생존 여부 | 연속 실패 시에만 |
| `GET /api/timeline` | 190KB | 검증된 리셋 이력 전체 | 사용하지 않음 (필요하면 하루 1회) |
| `GET /api/feed` | 74KB | Tibo 게시물 원본과 `stale` 플래그 | 사용하지 않음 |
| `/feed.xml`, `/data/codex-resets.json` | | Atom 피드, CC BY 4.0 이력 데이터 | 사용하지 않음 |
| `https://codex-reset.com/mcp` | | MCP 서버 (`get_reset_forecast` 등) | 사용하지 않음 |

- 응답은 Cloudflare를 거치므로 `Accept-Encoding: gzip`을 보내면 전송량이 줄어듭니다.
- `/api/forecast?tz=<IANA>`는 유력 시간대를 현지화합니다. 그러나 .NET Framework에는 Windows 시간대 ID를 IANA ID로 변환하는 API가 없으므로, `time_window`(UTC 시 단위)를 로컬에서 직접 변환합니다.

### 2.3 판정 규칙 (사이트 공식 규칙을 그대로 따름)

1. **글로벌 리셋 확정**: `push/latest.alert.kind == "reset"`이고 `alert.id`가 처음 보는 값일 때 확정합니다. 같은 의미로 `forecast.last_reset_at`이 앞으로 이동해도 확정입니다. 둘 다 확인되면 신뢰도가 가장 높습니다.
2. **리셋 예고(Watch)**: `alert.kind == "watch"`일 때입니다. `forecast.latest_alert.state`는 `active` / `expired` / `confirmed` 중 하나이며, `active`인 동안만 예고 화면을 유지합니다.
3. **`forecast.official_signal`**: 현재 활성 상태인 Watch만 담고, 창이 닫히거나 리셋이 발생하면 `null`이 됩니다. 시간 창은 OpenAPI의 `AlertWindow` 스키마(`label`, `start_at`, `end_at`, `time_zone`, `target_kind`, `target_at`)를 따릅니다.
4. **확률 상승은 리셋이 아닙니다.** 확률은 "예보" 표시와 선택형 임계값 알림에만 사용합니다.
5. 적립 리셋 관련 상태(`banked_state`)는 글로벌 리셋 시각이나 주기를 바꾸지 않습니다. 별도 정보로만 취급합니다.

> ⚠️ 미검증: `official_signal`과 `kind: "watch"`의 실제 객체는 아직 관측하지 못했습니다. 구현 시 Watch를 처음 수신하면 원본 JSON을 로그에 1회 기록하고 `docs/fixtures/`에 추가합니다.

### 2.4 `forecast` 주요 필드 (fixture: `cr_forecast.json`)

- 문서화된 필드: `probabilities.rounded_24h`, `probabilities.rounded_48h`, `confidence`, `last_reset_at`, `age_days`, `official_signal`, `updated_at`, `latest_alert`
- 실측 예시: 24h 12%, 48h 23%, `confidence: "medium"`, `time_window: 3 AM - 6 AM UTC` (한국 시간 12~15시), `cadence.recent_median_days: 2.6`
- `time_window`, `cadence`, `wait_comparison`은 비문서 필드입니다. 화면 보조 정보로만 사용하고, 필드가 없어도 동작해야 합니다.

## 3. 소스 B: opentherank.com (보조 글로벌 소스, 폴백 전용)

- Astro로 만든 정적 사이트이며 JSON API가 없습니다. 데이터는 HTML에 포함되어 있습니다.
- `<section class="cx-hero" data-last="2026-12-12T04:09:55.719Z" data-last-id="2131602423676641488">`: 마지막 리셋 발표 시각과 X 게시물 ID입니다.
- `<a class="cx-stamp" data-id=… data-at=… data-type="regular|banked|both|announced|today">`: 리셋 이력 스탬프입니다.
- 페이지 크기가 363KB이고 `Cache-Control: max-age=0`이므로 폴링 비용이 큽니다. **codex-reset.com이 30분 이상 실패할 때만** 15분 간격으로 `data-last`를 교차 확인합니다.
- 화면 문구 구분(`yes` / `likely` / `no`)은 "발표됨, 아직 적용 확인 전" 상태를 분리하는 참고 사례입니다.

## 4. 소스 C: `codex app-server` (개인 창 리셋, 1차 개인 소스)

### 4.1 개요

- Codex CLI에 포함된 공식 로컬 서버입니다. JSON-RPC 2.0을 stdio로 주고받으며, 메시지는 한 줄에 하나씩 보냅니다.
- 인증과 토큰 갱신은 Codex가 직접 처리합니다. ResetCast는 `auth.json`을 읽지 않습니다.
- 사용하는 메서드는 `initialize`, `initialized`(알림), `account/rateLimits/read` 세 가지뿐입니다. 대화나 추론을 시작하는 메서드는 호출하지 않으므로 사용량을 소모하지 않습니다.
- 스키마는 `codex app-server generate-json-schema --out <dir>` 명령으로 언제든 다시 생성할 수 있습니다. 명령에 `[experimental]` 표시가 있으므로, 버전이 바뀌면 이 명령으로 스키마를 다시 확인합니다.

### 4.2 호출 순서

```jsonc
→ {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"clientInfo":{"name":"resetcast","version":"0.1.0"}}}
← {"id":1,"result":{...}}
→ {"jsonrpc":"2.0","method":"initialized"}
→ {"jsonrpc":"2.0","id":2,"method":"account/rateLimits/read"}
← (관련 없는 알림 몇 개: remoteControl/status/changed, skills/changed ...)  // id로 응답을 구분합니다.
← {"id":2,"result":{...}}
```

### 4.3 응답 (`GetAccountRateLimitsResponse`)

```text
rateLimits            RateLimitSnapshot   // 단일 버킷 호환 뷰
rateLimitsByLimitId   {limitId: RateLimitSnapshot}   // 예: "codex"
rateLimitResetCredits {availableCount, credits[]: {id, resetType, status, grantedAt, expiresAt, title, description}}
accountId, ordinaryUsageAllowed, rateLimitUpsell

RateLimitSnapshot = {limitId, limitName, planType, primary?, secondary?, credits?, rateLimitReachedType?, spendControlReached?, individualLimit?}
RateLimitWindow   = {usedPercent:int, windowDurationMins:int?, resetsAt:int64? (Unix 초)}
```

- 푸시 알림 `account/rateLimits/updated`는 `{rateLimits: RateLimitSnapshot}`를 전달합니다. 연결을 유지하는 모드에서만 받을 수 있습니다.
- `rateLimitReachedType`이 `null`이 아니면 한도가 소진된 상태입니다 (`rate_limit_reached` 등).
- `credits.status`는 `available` / `redeeming` / `redeemed` / `unknown` 중 하나입니다.

### 4.4 실측 결과 (codex-cli 0.177.3, 2026-12-14)

- `initialize`는 0.11초, `account/rateLimits/read`는 0.68초 걸렸습니다. **프로세스 실행부터 종료까지 총 0.8초**이므로 필요할 때마다 실행하는 방식으로 충분합니다.
- prolite 플랜에서는 **`primary`가 주간 창(10080분)이었고 `secondary`는 `null`**이었습니다. 따라서 창의 종류는 반드시 `windowDurationMins`로 판별합니다 (300 = 5시간, 10080 = 주간). `primary`를 5시간 창으로 가정하면 안 됩니다.
- `codex.exe`의 크기는 389MB입니다. 연결을 상시 유지하면 메모리를 계속 차지하므로, 기본값은 "필요할 때 실행 후 종료"로 정합니다.

### 4.5 `codex.exe` 탐색 순서 (Windows)

1. 설정값 `CodexPath`가 있으면 그 경로를 사용합니다.
2. npm 전역 설치 경로의 네이티브 바이너리를 찾습니다: `%APPDATA%\npm\node_modules\@openai\codex\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\bin\codex.exe` (실측 경로). arm64 환경은 `codex-win32-arm64` / `aarch64-pc-windows-msvc`로 바꿔서 찾습니다.
3. `PATH`에서 `codex.exe`를 찾습니다. `codex.cmd` 셈(shim)은 node를 거쳐 실행되므로 마지막 수단으로만 사용합니다.
4. Codex Desktop 앱에 포함된 바이너리 경로는 아직 확인하지 못했습니다 (미검증).
5. 환경 변수 `CODEX_HOME`이 있으면 Codex가 그 값을 사용하므로 ResetCast는 별도로 처리하지 않습니다.

## 5. 소스 D: 비공개 `wham` 엔드포인트 (옵트인 폴백, 기본 꺼짐)

- `GET https://chatgpt.com/backend-api/wham/usage`, `GET …/wham/rate-limit-reset-credits`에 `Authorization: Bearer <~/.codex/auth.json의 tokens.access_token>`을 붙여 호출합니다.
- 응답 필드: `rate_limit.primary_window` / `secondary_window` → `used_percent`, `limit_window_seconds`, `reset_after_seconds`, `reset_at`, 그리고 `additional_rate_limits[]`가 있습니다.
- 공개 API가 아니므로 형식이 예고 없이 바뀔 수 있습니다. 토큰을 갱신하거나 파일에 쓰지 않으며, 토큰을 로그에 남기지 않습니다. app-server를 사용할 수 없는 환경에서 사용자가 명시적으로 켰을 때만 사용합니다.
- `POST …/consume`(리셋 크레딧 사용)은 **절대 호출하지 않습니다.**

## 6. GitHub 유사 프로젝트 분석

라이선스는 모두 확인했습니다. 코드를 그대로 가져오는 경우에는 `NOTICE`에 저작권 표기를 추가합니다.

| 저장소 | ★ | 스택 | 라이선스 | 차용할 것 |
|---|---|---|---|---|
| [steipete/CodexBar](https://github.com/steipete/CodexBar) | 23.7k | Swift, macOS | MIT | 기존 로그인 세션을 재사용하고 비밀번호를 저장하지 않는 원칙, 소스별 우선순위와 폴백 구조 (`docs/codex.md`) |
| [D1NOOO/codex-usage-monitor](https://github.com/D1NOOO/codex-usage-monitor) | 11 | **C#**, Windows 트레이 | MIT | 적응형 갱신 주기 (전경 30초, 기본 60초, 최소화 300초), 절전 복귀와 창 복원 시 즉시 갱신, 실패 시 캐시 유지와 백오프, 리셋 확인 직후 크레딧 재조회. **같은 언어이므로 구조를 직접 참고하기 좋습니다.** |
| [RHPLUSSEUNG/codex-usage-monitor](https://github.com/RHPLUSSEUNG/codex-usage-monitor) | 12 | **C#**, Windows | MIT | 5시간/주간 경계 시각에 자동 재조회, 드래그 가능한 컴팩트 바, app-server만 사용하고 인증 파일에 접근하지 않는 구조 |
| [upstream-ray/codex-usage-monitor](https://github.com/upstream-ray/codex-usage-monitor) | 37 | Rust, Win32 (~1.2MB) | MIT | 상태 표기 규칙 (`--` 미보고, `*` 오래된 값, `!` 인증 필요, `NET`/`429`/`5XX`/`ERR`), 네트워크 복구 시 재조회, 정확한 로컬 리셋 시각 툴팁, "리셋 후 5분이 지나도 새 값이 없으면 `--` 표시" |
| [vertopolkaLF/codex-minibar](https://github.com/vertopolkaLF/codex-minibar) | 55 | Rust, Windows/Linux 트레이 | Apache-2.0 | 리셋·잔량 부족 알림 종류, 트레이 아이콘에 리셋 카운트다운 표시, 조용한 시간대 설정, 저장 비밀값은 DPAPI로 보호 |
| [mooi218/codex-reset-notifier](https://github.com/mooi218/codex-reset-notifier) | 0 | Node.js | MIT | **"예정 시각만으로 알리지 않고 실제 회복을 확인한 뒤 알린다"** 상태 머신 (0% 확인 → 100% 확인 시 1회 알림), ntfy를 통한 휴대폰 알림 |
| [doggy8088/codex-reset-checker](https://github.com/doggy8088/codex-reset-checker) | 88 | Node.js | MIT | `wham` 폴백 경로, `limit_window_seconds`로 창을 판별하는 규칙, `reset_at`이 없을 때 `reset_after_seconds`로 대체, 403 `rate_limit_reset_ineligible` 처리 |
| [jordan-edai/codex-reset-watcher](https://github.com/jordan-edai/codex-reset-watcher) | 104 | Swift, macOS | MIT | 적립 리셋을 "지금 쓸지, 아껴 둘지" 안내하는 문구, 최소화한 로컬 스냅샷 캐시, `Cached`/`Stale` 표기 |
| [yurenpai/tibo-reset-live](https://github.com/yurenpai/tibo-reset-live) | 32 | Node.js | MIT | 예고 수신 후 폴링 가속 (평소 5분 → 예고 후 2분), 절전 복귀 후 이미 지난 예고 보정, `%LOCALAPPDATA%`에 중복 방지 기록 저장 |
| [mancitygalaxy/codex-reset-notifier](https://github.com/mancitygalaxy/codex-reset-notifier) | 1 | Cloudflare Workers | MIT | **예고와 실제 리셋의 중복 방지 키를 분리**, 예고 내용이 바뀌면 "예고 업데이트" 발송, 첫 실행 시 과거 이력은 기준선으로만 등록하고 알리지 않음, 전송 성공 후에만 "알림 완료" 기록 |
| [change-42-yhmm/quota-float](https://github.com/change-42-yhmm/quota-float) | 364 | Tauri | MIT | 항상 위 플로팅 위젯, 로그아웃·데이터 없음 상태에서 값을 지어내지 않는 원칙 |
| [inmve/codex-reset-alerts](https://github.com/inmve/codex-reset-alerts) | 0 | | | 아이디어: **리셋 전에 남은 한도를 다 쓰라고 알리기** ("use it or lose it") |

참고만 하고 차용하지 않는 것: 브라우저 쿠키 추출, X 직접 스크래핑, 계정 전환 기능, Electron/WebView/Tauri 같은 무거운 런타임.

## 7. 기술 스택 결정 근거

- 이 PC에는 MSVC, Rust, Clang이 없고 .NET SDK 11만 설치되어 있습니다.
- **C# + .NET Framework 4.8 (`net48`)**: Windows 10 1903 이상과 Windows 11에 런타임이 기본 포함되어 있으므로 추가 설치가 필요 없는 단일 exe를 만들 수 있습니다.
- 스파이크 실측: `dotnet build`가 1.8초 만에 끝났고, HTTPS 요청과 GDI+ 비트맵 생성을 포함한 exe의 크기가 **5,632바이트**였습니다. 빌드 시 `.exe.config`가 함께 생성되므로 이 파일 없이도 실행되는지 확인한 뒤 배포물에서 제외합니다.
- 대안과 비교:
  - C++ Win32 (hybrid CRT): exe 50~150KB, 메모리 5MB 수준으로 가장 가볍지만 툴체인 설치가 필요하고 JSON·HTTP·렌더링 코드가 길어집니다. 메모리가 문제가 될 때 이식을 검토합니다.
  - .NET NativeAOT: 1.5~3MB로 더 큽니다.
  - Python + PyInstaller: 10MB 이상이므로 제외합니다.
- `net48`의 단점은 상주 메모리(약 20~35MB)입니다. 화면을 갱신하지 않을 때는 렌더링을 멈추고 비트맵 캐시를 재사용해서 메모리와 CPU 사용을 줄입니다.

## 8. 참고 링크

- codex-reset.com: [개발자 문서](https://codex-reset.com/developers), [OpenAPI](https://codex-reset.com/openapi.json), [llms.txt](https://codex-reset.com/llms.txt)
- opentherank: [Codex Reset Tracker](https://opentherank.com/codex-reset/)
- OpenAI 도움말: [How banked Codex resets work](https://help.openai.com/en/articles/20001498-how-banked-codex-resets-work), [Paid weekly work and Codex rate limit resets](https://help.openai.com/en/articles/20001507-paid-weekly-work-and-codex-rate-limit-resets)
- 공식 app-server 문서: `openai/codex` 저장소의 `codex-rs/app-server/README.md`
