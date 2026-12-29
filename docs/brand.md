# ResetCast 브랜드 가이드

![brand sheet](../brand/brand-sheet.png)

로고와 아이콘 원본은 `tools/brand/gen_brand.py`로 생성합니다. README와 웹사이트의 TV 화면은 Windows 앱과 같은 렌더러로 그립니다.

```bash
python -I -B tools/brand/gen_brand.py          # SVG만 생성
python -I -B tools/brand/gen_brand.py --png    # PNG 미리보기와 app.ico까지 생성 (Edge와 Pillow 필요)
```

Windows에서 저장소 루트를 열고 다음 명령으로 한영 화면, 메뉴, 날씨 선택창, 업데이트 예시와 웹 체험용 파일을 갱신합니다. 실제 계정이나 서버 연결 없이 예시 데이터를 사용합니다.

```powershell
dotnet run --project tools/tests/ResetCast.Tests.csproj -c Release -- --screenshots .
```

## 1. 이름

**ResetCast** (리셋캐스트)

- 의미: **Reset**에 **Broadcast**(방송)와 **Forecast**(예보)를 합친 이름입니다. "리셋 소식을 방송하고 예보하는 TV"라는 콘셉트를 이름만으로 전달합니다.
- 표기 규칙: 문장에서는 `ResetCast`, 저장소와 패키지 ID는 `resetcast`, exe는 `ResetCast.exe`, 픽셀 워드마크는 `RESETCAST`로 표기합니다.
- 이름에 "Codex", "OpenAI", "Tibo"를 넣지 않습니다. 상표 문제와 공식 앱으로 오인될 위험을 피하기 위해서입니다. 설명문에서는 "for Codex"처럼 대상을 밝히는 용도로만 사용합니다.

## 2. 콘셉트와 톤

- **"바탕화면 구석의 리셋 전용 채널."** 작은 CRT TV가 평소에는 다음 리셋까지 로딩 바를 채우고, 예고가 나오면 속보를 띄우고, 리셋이 발생하면 100%와 함께 화면을 번쩍입니다.
- 톤은 친근한 기상캐스터처럼 정합니다. 확률은 "예보", 공식 신호는 "예고", 실제 발생은 "확정"으로 단어를 엄격히 구분합니다.
- 슬로건: `Reset forecasts, on air.` / `리셋 예보를 방송하는 작은 데스크톱 TV`

## 3. 로고

| 에셋 | 파일 | 용도 |
|---|---|---|
| 로고 마크 | `brand/logo-mark.svg` (256) | 앱 아이콘 48px 이상, README, 소셜 이미지 |
| 소형 아이콘 | `brand/icon-32.svg`, `brand/icon-16.svg` | 트레이 아이콘, 작은 exe 아이콘. 16px 버전은 화살표 대신 로딩 바만 표시합니다. |
| 워드마크 | `brand/wordmark.svg`, `brand/wordmark-dark.svg` | README 헤더, 릴리스 이미지 |
| 히어로 | `brand/hero.svg` | README 첫 화면 |
| 앱 아이콘 | `brand/app.ico` (16/24/32/48/64/256) | exe에 포함 (`<ApplicationIcon>`) |

- 로고 마크는 파란 TV 본체 안의 화면에 **시계 방향 픽셀 화살표(↻)**를 넣은 형태입니다. "TV + 리셋"을 한눈에 전달합니다.
- 여백: 마크 주변에 마크 너비의 1/8 이상을 비워 둡니다.
- 최소 크기: 화살표 버전은 24px 이상에서 사용하고, 그보다 작으면 16px 전용 버전을 사용합니다.
- 금지 사항: OpenAI 로고, Codex 로고, 실존 인물 사진이나 이름을 넣지 않습니다. 참고 이미지에 있던 "Astra" 로고는 OpenAI 모델명(GPT-6.3 Astra)과 겹치므로 사용하지 않고, 그 자리에 `RESETCAST` 워드마크를 넣습니다.

## 4. 컬러 팔레트

| 이름 | HEX | 역할 |
|---|---|---|
| Cast Blue | `#4C8DDB` | TV 본체 기본색 (그라데이션 `#7DB5F0` → `#4C8DDB` → `#3570C2`) |
| Ink Navy | `#13233B` | 워드마크, 스피커 그릴, 받침대, 본문 텍스트 |
| Bezel | `#1B2433` | 화면 테두리 (은색 림 `#AFC0D3`) |
| Screen | `#0A1018` | 화면 배경 |
| Phosphor Cyan | `#5FE3FF` | 기본 화면 텍스트와 바 테두리 |
| Phosphor Deep | `#22B8EA` | 진행 바 채움 |
| Signal White | `#F2F7FF` | 큰 숫자 |
| Power Orange | `#F2642D` | 전원 버튼, 강조 포인트 |
| Studio Peach | `#F7D9B5` | 홍보 이미지 배경 |
| Watch Amber | `#FFB23E` | 상태: 리셋 예고 |
| Landed Mint | `#45F0A2` | 상태: 리셋 확정, 한도 충전 |
| Static Gray | `#8A94A6` | 상태: 신호 없음 |
| Alert Red | `#FF5A5F` | 상태: 서비스 장애 배지 |

## 5. 타이포그래피

- **CastPixel 5×7**: 화면 텍스트 전용 비트맵 폰트입니다. `gen_brand.py`의 `FONT` 테이블이 원본이며, 앱은 이 테이블을 C# 배열로 옮겨 그대로 그립니다. 그래서 폰트 파일을 포함하지 않아도 되고 exe 크기가 늘지 않습니다. 대문자 A~Z, 숫자, `% . : - ! ? / + < > ( ) ' *`를 지원합니다.
- 글자 폭은 5칸, 자간은 1칸입니다. 배율은 머리글 2배, 큰 숫자 5배, 바닥글 1배입니다.
- 메뉴와 토스트 알림에는 시스템 폰트(Segoe UI, 맑은 고딕)를 사용합니다.
- TV와 업데이트 창의 한글은 [Galmuri](https://github.com/quiple/galmuri)에서 추출한 픽셀 글자를 사용합니다. 우클릭 메뉴에는 [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons)를 사용합니다.

## 6. TV 위젯 규격

![screens](../brand/screens.png)

### 6.1 치수 (100% DPI 기준 240×200)

| 요소 | 좌표 |
|---|---|
| 본체 | `x6 y4 w228 h172 r30` |
| 은색 림 / 베젤 | `x18 y14 w204 h132 r21` / `x21 y17 w198 h126 r19` |
| 화면 | `x28 y24 w184 h112 r13` |
| 머리글 (2배) | 화면 상단에서 +10, 가운데 정렬, 최대 14자 |
| 큰 숫자 (5배) | +30, 최대 5자 |
| 진행 바 | +73, 높이 11, 26칸 |
| 바닥글 (1배) | +92, 최대 28자 |
| 아래쪽 띠 | 스피커 그릴 7줄, 워드마크, LED 3개, 전원 버튼 |

### 6.2 화면 상태

| 상태 | 머리글 예시 | 큰 숫자 | 진행 바 | 색 |
|---|---|---|---|---|
| ON AIR (기본) | `LOADING...` | 현재 창의 경과율 `27%` | 경과율 | Cyan |
| FORECAST | `FORECAST 24H` | 24시간 확률 `72%` | 확률 | Cyan |
| 잔여 한도 | `5H LEFT` / `WEEKLY LEFT` | 잔여 한도 `68%` | 잔여율 | Cyan |
| 탁상시계 | 날짜와 요일 | 현지 시각 `14:25` | 날씨와 기온 | Cyan, Mint |
| WATCH | `WATCH STARTS` / `WATCH ENDS` | 남은 시간 `30H 39M` | 예고 창의 경과율 | Amber, 테두리 깜빡임 |
| LANDED | `RESET LANDED!` | `100%` | 가득 참 | Mint, 반짝임 |
| REFILL | `5H REFILLED` / `WEEKLY REFILL` | `100%` | 가득 참 | Mint |
| NO SIGNAL | `NO SIGNAL` | 없음 | 없음 | 회색 노이즈 |

- 예고 시작 전에는 시작까지, 시작 후에는 마감까지 남은 시간과 해당 날짜를 표시합니다. 확정 화면은 실제 리셋 시각을, 충전 화면은 다음 리셋 예정 시각을 표시합니다. 날짜는 진행 바 아래 1.5배 크기로 유지합니다. 머리글에 날씨 도시의 시간대 또는 PC 시간대를 표시합니다.
- 예고와 확정도 자동 채널 전환 간격을 따릅니다. 예고가 유효하면 순환 중 다시 나타납니다. 자동 전환을 끄면 해당 상태를 유지합니다.
- 글로벌 화면의 바닥글은 `DATA: CODEX-RESET.COM`을 표시합니다. 별도 안내 문구가 있으면 5초마다 출처와 번갈아 표시합니다. 바닥글을 클릭하면 `https://codex-reset.com/`을 엽니다.
- 배지: 서비스 장애는 화면 오른쪽 위 `SVC` 빨간 점으로, 오래된 데이터는 큰 숫자 뒤 `*`로 표시합니다.

### 6.3 애니메이션

- 전원 켜짐: 가로선이 펼쳐지는 CRT 효과를 0.4초 동안 재생합니다.
- `LOADING...`의 점은 1초 주기로 순환합니다.
- LANDED: 화면을 3번 번쩍이고, 진행 바를 쓸어 채우고, TV가 살짝 튀어 오릅니다.
- WATCH: 앰버색 테두리를 1Hz로 깜빡입니다.
- 마우스를 올리면 자동 전환이 멈추고 펫은 손을 흔듭니다. 드래그하면 화면 가장자리에 달라붙습니다.
- 기본 채널 전환 간격은 15초입니다. 처음 시계가 표시되거나 날씨 지역을 고르면 5초 뒤 준비된 채널로 전환합니다. 시계의 콜론은 2초마다 한 번 깜빡입니다.
- 애니메이션이 없을 때는 렌더링을 멈춥니다. 카운트다운은 분 단위로만 다시 그립니다.

## 7. 문구 (Voice)

| 상황 | 한국어 | English |
|---|---|---|
| 예보 | 오늘 리셋 확률 62%입니다. 유력 시간대는 12~15시입니다. | 62% chance of a reset today. Likely 12:00–15:00. |
| 예고 | 리셋 예고가 떴습니다. 15:00까지 리셋될 가능성이 높습니다. | Reset watch is on. Expected by 15:00. |
| 확정 | 리셋이 확정되었습니다. 지금 바로 다시 사용할 수 있습니다. | Reset landed. You're good to go. |
| 개인 예고 | 5시간 한도가 10분 뒤 충전됩니다. | Your 5h limit refills in 10 min. |
| 개인 충전 | 5시간 한도가 충전되었습니다. | Your 5h limit is back. |
| 남은 한도 | 주간 한도가 41% 남았고 6시간 뒤 리셋됩니다. 지금 쓰는 것이 좋습니다. | 41% of your weekly limit left, resets in 6h. Use it. |
| 적립 리셋 | 적립 리셋 1개가 내일 13:00에 만료됩니다. | A banked reset expires tomorrow at 13:00. |
| 신호 없음 | 데이터를 받지 못했습니다. 60초 뒤 다시 시도합니다. | No signal. Retrying in 60s. |

## 8. 상표와 고지

- README와 앱 정보 창에 다음 문구를 넣습니다: `ResetCast is an independent project and is not affiliated with OpenAI. "Codex" is a trademark of OpenAI.`
- 데이터 출처: `Data: codex-reset.com` (화면 표시 규칙은 §6.2를 따릅니다)
