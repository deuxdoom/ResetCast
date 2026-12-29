// TV 화면 순환과 영어·한국어 전환. 스크립트가 없어도 영어 페이지는 그대로 읽을 수 있습니다.
(() => {
  const STATES = {
    onair: ["ON AIR", "How much of your current 5-hour or weekly limit window has elapsed.",
      "5시간 또는 주간 한도 주기에서 시간이 얼마나 지났는지 보여 줍니다."],
    forecast: ["FORECAST 24H", "The chance of a reset within 24 hours. By default, one alert per cycle at 70% or higher.",
      "24시간 안에 리셋될 확률입니다. 기본 설정에서는 70% 이상이 되면 리셋 주기마다 한 번 알립니다."],
    watch: ["WATCH ENDS", "In this example the watch ends on December 30 at 16:59 KST. The reset still needs confirmation.",
      "예시 화면의 예고 마감은 한국 시각 12월 30일 16시 59분입니다. 실제 리셋은 별도로 확인합니다."],
    landed: ["RESET LANDED!", "A global reset is confirmed by data. The footer shows which of your limits refilled.",
      "전체 리셋이 데이터로 확인됐습니다. 이어서 화면 아래쪽에 어떤 한도가 충전됐는지 표시합니다."],
    refill: ["5H REFILLED", "Your own 5-hour or weekly usage has actually dropped.",
      "내 5시간 또는 주간 사용률이 실제로 내려간 것을 확인했습니다."],
    nosignal: ["NO SIGNAL", "Nothing to report yet. After a failed check, older values are marked with *.",
      "보고할 데이터가 없습니다. 조회에 실패하면 이전 값에 *를 붙여 표시합니다."]
  };

  const KO = {
    title: "ResetCast · Codex 사용 한도 리셋을 방송하는 작은 TV",
    skip: "본문으로 건너뛰기",
    "nav.how": "작동 방식", "nav.features": "특징", "nav.install": "설치",
    "hero.title": "리셋 예보를<br>방송하는 작은 TV",
    "hero.lead": "Windows 바탕화면에 두는 작은 레트로 TV입니다. Codex 사용 한도가 리셋되는 시점을 알려 주고, <em>내</em> 한도가 실제로 돌아왔는지도 다시 확인합니다.",
    "hero.download": "Windows용 내려받기", "hero.demo": "브라우저에서 체험하기", "nav.demo": "체험하기",
    "demo.title": "리모컨으로 직접 켜 보세요",
    "demo.intro": "TV를 옮기고 알림을 울려 보세요. 로그인 없이 예시 한도와 날씨로 체험할 수 있습니다.",
    "demo.reset": "처음으로", "demo.prev": "이전 채널", "demo.next": "다음 채널", "demo.mode": "체험 모드",
    "demo.pet": "펫", "demo.clock": "시계", "demo.odds": "24시간 리셋 확률",
    "demo.threshold": "알림 기준인 70%를 넘겨 보세요.",
    "demo.sound": "실제 알림음 듣기", "demo.watch": "예고음", "demo.landed": "확정음",
    "demo.usage": "5시간 사용률 다시 확인하기", "demo.same": "82% 유지", "demo.drop": "0%로 감소",
    "demo.acts": "펫 동작 고르기", "demo.wave": "손 흔들기", "demo.jump": "점프",
    "demo.run": "달리기", "demo.inspect": "돋보기", "demo.think": "생각하기", "demo.charge": "충전하기",
    "demo.petTip": "펫을 누르면 손을 흔들어요. Windows 앱에서는 알림을 기다리며 혼자 놀기도 합니다.",
    "demo.temp": "예시 기온", "demo.sky": "예시 날씨", "demo.sun": "맑음", "demo.cloud": "흐림",
    "demo.rain": "비", "demo.snow": "눈",
    "demo.clockTip": "날짜와 시각은 지금 쓰는 기기를 따릅니다. 실제 날씨는 Windows 앱에서 도시를 선택하면 볼 수 있어요.",
    "fact.size": "약 185KiB 단일 exe", "fact.install": "설치 과정 없음", "fact.deps": "외부 의존성 0개",
    "tv.next": "다음 화면 보기", "tv.screens": "화면 선택",
    "how.title": "확률에서 실제 충전까지",
    "how.lead": "네 가지 화면은 확실성의 수준이 각각 다릅니다. ResetCast는 이 단계들을 서로 섞지 않습니다.",
    "s1.t": "약속이 아닌 확률",
    "s1.p": "24시간 안에 리셋될 확률을 보여 줍니다. 기본 설정에서는 확률이 70%에 도달하면 리셋 주기마다 한 번 알립니다.",
    "s2.t": "카운트다운이 붙은 예고",
    "s2.p": "예고 시작 전에는 시작까지, 시작 후에는 마감까지 남은 시간을 표시합니다. 월·일과 시각은 날씨 도시의 시간대를 따르고, 도시 시간대를 모르면 PC 기준으로 표시합니다.",
    "s3.t": "데이터로 확인한 확정",
    "s3.p": "초록색 화면 효과와 확정음은 데이터가 리셋 완료를 보고했을 때만 나옵니다. 예정 시각만 보고 판단하지 않습니다. 이어서 내 한도를 다시 읽어 어떤 창의 사용률이 내려갔는지 보여 줍니다.",
    "s4.t": "직접 확인한 내 한도",
    "s4.p": "내 5시간 또는 주간 창이 리셋되고 20초가 지나면 로컬 Codex CLI로 사용률을 다시 조회합니다. 사용률이 실제로 내려갔을 때만 REFILL을 표시하고, 10분 동안 확인하지 못하면 미확인으로 표시합니다.",
    rule: "<b>원칙:</b> 예보 확률이나 카운트다운이 0에 도달한 것만으로는 확정 알림을 보내지 않습니다. 확정은 새로 받은 데이터로만 판단합니다.",
    "f.title": "잊고 지낼 만큼 작고, 믿을 만큼 신중합니다",
    "f.lead": "하루 종일 켜 두는 위젯에 맞춰 설계했습니다.",
    "f1.t": "작은 파일 하나",
    "f1.p": "설치 과정과 외부 패키지가 없는 exe 파일 하나입니다. Windows 10(1903 이상)과 Windows 11에 기본으로 포함된 .NET Framework 4.8에서 실행됩니다.",
    "f2.t": "전체와 개인 한도를 한 화면에",
    "f2.p": "LED 세 개가 왼쪽부터 전체 리셋 신호, 5시간 한도, 주간 한도의 상태를 보여 줍니다.",
    "f3.t": "중복 없이 정확하게",
    "f3.p": "절전에서 복귀하거나 시계가 바뀌거나 네트워크가 다시 연결되면 곧바로 다시 조회합니다. 같은 알림은 앱을 다시 시작해도 한 번만 보냅니다.",
    "f4.t": "기본은 개인정보 보호",
    "f4.p": "개인 한도는 로컬 Codex CLI로 조회합니다. 직접 조회를 따로 켠 경우에만 인증 파일을 읽습니다.",
    "f5.t": "데이터 출처를 배려하는 조회",
    "f5.p": "codex-reset.com에는 1분에 한 번을 넘지 않게 요청하고, 오류가 나면 간격을 늘리며, 화면에 출처를 표시합니다. 30분 동안 새 데이터를 받지 못했을 때만 OpenTheRank를 확인합니다.",
    "f6.t": "칩튠 알림과 조용한 대기",
    "f6.p": "예고와 확정에 각각 짧은 합성 효과음을 재생하고 Windows 알림도 보냅니다. TV는 가끔 꾸벅 졸거나 별을 따라 눈을 움직입니다. 대기 동작과 효과음, 알림을 따로 끌 수 있습니다.",
    "c.strip": "잔여 한도 · 펫 모드 · 날씨가 표시된 탁상시계",
    "c.title": "화면 구석에서 방해하지 않습니다",
    "c.drag": "드래그", "c.click": "클릭", "c.dbl": "더블클릭", "c.right": "우클릭", "c.hover": "마우스 올리기",
    "c.drag.p": "원하는 위치로 옮깁니다. 화면 가장자리에 붙고, 모니터마다 위치를 기억합니다.",
    "c.click.p": "다음 채널을 30초간 표시합니다. 리셋 확정 화면에서는 클릭하면 알림을 닫습니다.",
    "c.rotate": "자동 전환",
    "c.rotate.p": "예고와 확정 화면도 설정한 간격에 따라 넘어갑니다. 기본은 15초이며 자동 전환을 끄면 화면을 유지합니다.",
    "c.dbl.p": "즉시 새로고침합니다. 전체 리셋 정보는 서버가 정한 요청 간격을 지켜서 조회합니다.",
    "c.right.p": "자동 채널 전환, 가끔 딴짓하기, 펫 모드, 크기, 소리, 알림을 설정합니다. 탁상시계에서 시각과 날짜, 요일을 고정하고 날씨를 볼 도시도 선택할 수 있습니다. ResetCast 정보에서 버전을 보고 업데이트를 바로 확인할 수 있습니다.",
    "c.tray": "트레이 아이콘",
    "c.tray.p": "TV를 우클릭해 ‘트레이로 숨기기’를 선택해도 한도 조회와 알림은 계속됩니다. 트레이 아이콘을 클릭하거나 우클릭 메뉴에서 ‘위젯 표시’를 선택하면 TV가 다시 나타납니다.",
    "c.hover.p": "마우스를 올려 두면 채널 전환이 잠시 멈춥니다. 펫 모드에서는 TV가 손을 흔듭니다.",
    "c.ini": "처음 실행하면 실행 파일 옆에 <code>ResetCast.ini</code>가 생깁니다. Windows 표시 언어에 따라 TV와 메뉴, 알림이 한국어 또는 영어로 표시됩니다.",
    "u.title": "새 버전도 TV로 알려 드립니다",
    "u.lead": "실행 1분 뒤부터 하루에 한 번 GitHub에서 새 버전을 확인합니다. 바로 확인하려면 TV나 트레이 아이콘을 우클릭하고 <b>ResetCast 정보 → 업데이트 확인</b>을 선택하세요.",
    "u.example": "1.0.1에서 1.0.2로 업데이트하는 예시 화면입니다.",
    "u1.t": "받기",
    "u1.p": "지금 업데이트를 누르면 현재 파일 옆에 새 <code>ResetCast.exe</code>를 받습니다. 이 단계에서 창을 닫으면 업데이트가 취소됩니다.",
    "u2.t": "확인",
    "u2.p": "GitHub가 공개한 크기·SHA-256과 일치하고, 제품명과 버전이 릴리스와 같을 때만 다음 단계로 넘어갑니다.",
    "u3.t": "교체",
    "u3.p": "실행 중인 파일의 이름을 <code>ResetCast.exe.old</code>로 바꾸고 그 자리에 새 파일을 넣습니다. 설정, 알림 이력, TV 위치는 그대로 유지됩니다.",
    "u4.t": "재시작",
    "u4.p": "새 TV가 나타나면 이전 버전이 종료되고, 화면에 1분 동안 UPDATED가 표시됩니다. 30초 안에 나타나지 않으면 이전 파일로 되돌립니다.",
    "u.rule": "<b>내 선택:</b> 지금 업데이트를 누르기 전에는 아무것도 바뀌지 않습니다. 나중에를 누르면 다음 날 다시 알려 주고, <code>UpdateCheck=false</code>로 자동 확인을 끌 수 있습니다. GitHub에는 앱 이름과 버전만 보냅니다.",
    "i.title": "1분이면 시작할 수 있습니다",
    "i1.t": "내려받기",
    "i1.p": "<a href=\"https://github.com/deuxdoom/ResetCast/releases/latest\">최신 릴리스</a>에서 <code>ResetCast.exe</code>와 <code>SHA256SUMS.txt</code>를 내려받습니다.",
    "i2.t": "확인",
    "i2.p": "<code>Get-FileHash .\\ResetCast.exe -Algorithm SHA256</code>의 결과를 <code>SHA256SUMS.txt</code>와 비교합니다. 아직 코드 서명이 없어서 처음 실행할 때 SmartScreen 경고가 나올 수 있습니다.",
    "i3.t": "실행",
    "i3.p": "쓰기 가능한 폴더에서 실행합니다. 안내가 뜨면 <a href=\"https://dotnet.microsoft.com/ko-kr/download/dotnet-framework/net48\">.NET Framework 4.8 런타임</a>을 설치하고 다시 실행하세요. 내 한도는 <a href=\"https://developers.openai.com/codex/cli/\">Codex CLI</a>에 로그인하면 보입니다.",
    "b.t": "소스에서 빌드",
    "b.p": "Windows에 .NET SDK 8 이상, .NET Framework 4.8 SDK와 타기팅 팩, Visual Studio C++ 개발 도구(MSVC x86, Windows SDK)를 준비합니다.",
    "x.t": "선택형 네트워크 기능",
    "x.p": "날씨 제공은 <a href=\"https://open-meteo.com/\">Open-Meteo</a>입니다. 날씨, 개인 한도 직접 조회, ntfy 휴대폰 알림은 기본으로 꺼져 있습니다. 사용하기 전에 <a href=\"https://github.com/deuxdoom/ResetCast/blob/main/SECURITY.md\">SECURITY.md</a>를 확인하세요.",
    "p.t": "데스크톱 펫",
    "p.p": "우클릭으로 펫 모드를 켜세요. 펫이 가끔 뛰어놀거나 돋보기를 꺼냅니다. 마우스를 올리면 인사하고 클릭하면 한도가 보입니다. ‘펫 패키지 저장’으로 9가지 동작을 호환 클라이언트에 내보낼 수 있습니다.",
    "foot.data": "전체 리셋 데이터는 <a href=\"https://codex-reset.com/\">codex-reset.com</a>에서, 대체 발표 시각은 <a href=\"https://opentherank.com/codex-reset/\">OpenTheRank</a>에서 가져옵니다. 확정음의 마지막 부분은 Fupi의 “Win Jingle”(CC0)을 편곡했습니다.",
    "foot.legal": "ResetCast는 독립 프로젝트이며, OpenAI와 제휴하거나 OpenAI의 승인을 받은 제품이 아닙니다. “Codex”는 OpenAI의 상표입니다.",
    "foot.fonts": "글꼴: <a href=\"https://sun.fo/suite/\">SUITE</a>, <a href=\"https://github.com/quiple/galmuri\">Galmuri</a> (두 글꼴 모두 SIL Open Font License)",
    "foot.license": "MIT 라이선스", "foot.security": "보안", "foot.notice": "고지"
  };

  const order = Object.keys(STATES);
  const stage = document.querySelector(".stage");
  const tv = document.getElementById("tv");
  const flash = tv.querySelector(".flash");
  const images = [...tv.querySelectorAll("img")];
  const dots = [...document.querySelectorAll(".dots button")];
  const name = document.getElementById("state-name");
  const text = document.getElementById("state-text");
  let lang = "en", index = 0, timer = 0;

  function show(next, animate) {
    index = (next + order.length) % order.length;
    const key = order[index];
    images.forEach(img => img.classList.toggle("on", img.dataset.state === key));
    dots.forEach(dot => dot.setAttribute("aria-pressed", String(dot.dataset.state === key)));
    stage.dataset.state = key;
    name.textContent = STATES[key][0];
    text.textContent = STATES[key][lang === "ko" ? 2 : 1];
    if (animate) {
      flash.classList.remove("go");
      void flash.offsetWidth;
      flash.classList.add("go");
    }
  }

  function pick(next) {
    stage.dataset.paused = "";
    clearInterval(timer);
    show(next, true);
  }

  tv.addEventListener("click", () => pick(index + 1));
  dots.forEach((dot, i) => dot.addEventListener("click", () => pick(i)));
  const reduced = matchMedia("(prefers-reduced-motion: reduce)");
  let inView = false;
  function rotate() {
    clearInterval(timer);
    if (inView && !reduced.matches && !document.hidden && !stage.hasAttribute("data-paused"))
      timer = setInterval(() => show(index + 1, true), 3600);
  }
  new IntersectionObserver(([entry]) => { inView = entry.isIntersecting; rotate(); }).observe(stage);
  document.addEventListener("visibilitychange", rotate);
  reduced.addEventListener("change", rotate);

  const nodes = [...document.querySelectorAll("[data-i18n]")];
  const labels = [...document.querySelectorAll("[data-i18n-label]")];
  const english = new Map(nodes.map(n => [n, n.innerHTML]));
  const englishLabels = new Map(labels.map(n => [n, n.getAttribute("aria-label")]));
  const englishTitle = document.title;
  const toggle = document.getElementById("lang");

  function setLang(next) {
    lang = next;
    const ko = next === "ko";
    document.documentElement.lang = next;
    for (const image of document.querySelectorAll("[data-shot]"))
      image.src = "img/" + image.dataset.shot + (ko ? "-ko.png" : ".png");
    document.title = ko ? KO.title : englishTitle;
    nodes.forEach(n => { n.innerHTML = ko && KO[n.dataset.i18n] ? KO[n.dataset.i18n] : english.get(n); });
    labels.forEach(n => n.setAttribute("aria-label", ko ? KO[n.dataset.i18nLabel] : englishLabels.get(n)));
    toggle.textContent = ko ? "English" : "한국어";
    toggle.lang = ko ? "en" : "ko";
    show(index, false);
    document.dispatchEvent(new Event("resetcast-language"));
  }

  toggle.addEventListener("click", () => {
    setLang(lang === "ko" ? "en" : "ko");
    try { localStorage.setItem("resetcast-lang", lang); } catch (e) { /* 저장소를 쓸 수 없으면 이번 방문에만 적용합니다. */ }
  });

  let saved = null;
  try { saved = localStorage.getItem("resetcast-lang"); } catch (e) { /* 무시합니다. */ }
  const query = new URLSearchParams(location.search).get("lang");
  const browser = (navigator.language || "").toLowerCase().startsWith("ko") ? "ko" : "en";
  const initial = query === "ko" || query === "en" ? query : saved || browser;
  if (initial === "ko") setLang("ko");
})();
