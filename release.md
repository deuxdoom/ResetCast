## 🚀 What's New in 1.0.0

### ✨ 새 기능

- **한도 위젯**　바탕화면의 작은 TV에서 Codex의 5시간·주간 한도가 얼마나 남았는지 확인하세요.
- **리셋 예보**　24시간 내 전체 리셋 확률이 70% 이상이면 주기마다 한 번 알려 줍니다.
- **리셋 예고**　일정이 발표되면 주황색 TV 화면에 리셋까지 남은 시간이 표시됩니다.
- **리셋 확정**　전체 리셋이 확인되면 전용 효과음과 함께 Windows 알림을 보냅니다.
- **내 한도 충전 확인**　전체 리셋 후 내 5시간 한도와 주간 한도 중 어느 쪽이 충전됐는지 알려 줍니다.
- **자동 채널 전환**　15초마다 경과 시간, 예보, 남은 한도와 시계를 차례로 보여 줍니다.
- **펫 모드**　TV가 작은 펫으로 변해 뛰어놀고 마우스를 올리면 손을 흔듭니다.
- **탁상시계**　현재 시각과 날짜, 요일을 표시하고 도시를 선택하면 날씨와 기온도 보여 줍니다.
- **우클릭 메뉴**　TV나 트레이 아이콘을 우클릭하고 **ResetCast 정보**를 열면 버전을 확인하거나 GitHub로 이동할 수 있습니다.
- **자동 업데이트**　새 버전이 나오면 TV 모양 창으로 알리고, 버튼 하나로 파일을 바꾼 뒤 다시 실행합니다.
- **한국어·영어 자동 전환**　Windows 표시 언어에 맞춰 TV 화면과 메뉴, 알림을 표시합니다.
- **실행 환경 안내**　.NET Framework 4.8 이상이 필요하면 실행할 때 Microsoft 다운로드 주소와 페이지 열기 버튼이 표시됩니다.
- **[웹 체험](https://deuxdoom.github.io/ResetCast/?lang=ko#preview)**　설치나 로그인 없이 알림음을 듣고 TV와 펫, 시계를 조작할 수 있습니다.

---

### 📦 설치 방법

[ResetCast.exe](https://github.com/deuxdoom/ResetCast/releases/download/v1.0.0/ResetCast.exe)를 쓰기 가능한 폴더에 저장하고 실행하세요. 설정 파일은 같은 폴더에 자동으로 생깁니다.
전체 리셋 알림은 바로 받을 수 있습니다. 내 한도도 보려면 [Codex CLI](https://developers.openai.com/codex/cli/)에 로그인하세요.

### 🔐 파일 검증

PowerShell에서 `Get-FileHash .\ResetCast.exe -Algorithm SHA256`을 실행하고 [SHA256SUMS.txt](https://github.com/deuxdoom/ResetCast/releases/download/v1.0.0/SHA256SUMS.txt)의 값과 비교하세요.

**💬 [질문과 제보](https://github.com/deuxdoom/ResetCast/issues)** · **🔍 [전체 변경 기록](https://github.com/deuxdoom/ResetCast/blob/v1.0.0/changelog.md)**
