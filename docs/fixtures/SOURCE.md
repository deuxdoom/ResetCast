# Fixtures

파서와 판정 로직의 셀프테스트(`ResetCast.exe --selftest`)에 사용하는 응답 샘플입니다. 구현 중에는 사이트를 다시 호출하지 말고 이 파일들을 사용합니다.

| 파일 | 출처 | 비고 |
|---|---|---|
| `cr_push_latest.json` | `GET https://codex-reset.com/api/push/latest` | 2026-12-14 실측, `kind: reset` |
| `cr_push_latest_watch.synthetic.json` | OpenAPI `PushLatest` 스키마 기반 합성 | `kind: watch` 실물은 아직 관측하지 못함 |
| `cr_forecast.json` | `GET /api/forecast` | 2026-12-14 실측, `official_signal: null` |
| `cr_forecast_watch.json` | `GET /api/forecast` | 2026-12-19 실측, 한국 시각으로 자정을 넘는 예고. 시작은 공지 시각과 같고 마감은 다음 날 09시입니다. |
| `cr_status.json` | `GET /api/status` | 실측, Codex 일부 기능 저하(degraded) 상태 |
| `cr_reset_poll.json` | `GET /api/reset-poll` | 실측, 비문서 필드가 많으므로 참고용으로만 사용 |
| `cr_timeline_head.json` | `GET /api/timeline` | 실측 응답에서 앞쪽 이벤트 6개만 남김 (원본 약 190KB) |
| `as_rate_limits_weekly_only.json` | `codex app-server` → `account/rateLimits/read` | 실측 구조(prolite, 주간 창만 존재), ID와 시각은 가림 |
| `as_rate_limits_5h_weekly.synthetic.json` | 같은 스키마 기반 합성 | 5시간 창과 주간 창, 리셋 크레딧 1개 |
| `as_rate_limits_updated.synthetic.json` | `account/rateLimits/updated` 알림 합성 | 5시간 창이 0%로 회복된 경우 |
| `otr_hero_snippet.html` | `https://opentherank.com/codex-reset/` | `data-last` 속성이 있는 hero 태그와 마지막 stamp 3개 |

Data: [codex-reset.com](https://codex-reset.com/), 출처를 표기하는 조건으로 사용합니다.
