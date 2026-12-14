// 체험용 값만 씁니다. 계정, 위치, 알림 권한과 외부 데이터 연결이 필요 없습니다.
(() => {
  const root = document.querySelector(".studio");
  const get = selector => root.querySelector(selector);
  const all = selector => root.querySelectorAll(selector);
  const widget = get("#widget"), field = get(".playfield");
  widget.innerHTML = `
    <img class="cabinet" src="preview/cabinet.png" width="480" height="400" loading="lazy" draggable="false" alt="">
    <svg class="dial" viewBox="0 0 240 200" aria-hidden="true">
      <text id="dial-head" x="120" y="46"></text>
      <path id="dial-digits"/>
      <path id="dial-colon"/>
      <rect class="track" x="40" y="97" width="160" height="11" rx="2"/>
      <path id="dial-meter"/>
      <text id="dial-foot" x="120" y="124"></text>
      <circle cx="168" cy="160" r="2.3"/><circle cx="176" cy="160" r="2.3"/><circle cx="184" cy="160" r="2.3"/>
    </svg>
    <span class="sky-icon" hidden></span>
    <span class="sprite" hidden></span>`;
  const chance = get("#chance"), temp = get("#temp");
  const pet = get(".sprite"), sky = get(".sky-icon");
  const motion = matchMedia("(prefers-reduced-motion: reduce)");
  const tr = (ko, en) => document.documentElement.lang === "ko" ? ko : en;
  const personal = ["elapsed", "forecast", "remaining", "clock"];
  const digits = {
    "0": [14,17,19,21,25,17,14], "1": [4,12,4,4,4,4,14], "2": [14,17,1,2,4,8,31],
    "3": [31,2,4,2,1,17,14], "4": [2,6,10,18,31,2,2], "5": [31,16,30,1,1,17,14],
    "6": [6,8,16,30,17,17,14], "7": [31,1,2,4,8,8,8], "8": [14,17,17,14,17,17,14],
    "9": [14,17,17,15,1,2,12], "%": [24,25,2,4,8,19,3], ":": [0,4,4,0,4,4,0]
  };
  let channel, usage, fired, forecast, weather, deadline, timer, audioError;
  let drag, moved, x = .5, y = .5, inView = false;

  function dial(head, value, percent, foot) {
    get("#dial-head").textContent = head;
    get("#dial-foot").textContent = foot;
    const scale = channel === "clock" ? 5.5 : 5;
    let d = "", colon = "", bar = "";
    let left = 120 - (value.length * 6 - 1) * scale / 2;
    for (const ch of value) {
      let glyph = "";
      digits[ch].forEach((bits, row) => {
        for (let i = 0; i < 5; i++)
          if (bits & (16 >> i)) glyph += `M${left + i*scale} ${54 + row*scale}h${scale}v${scale}h-${scale}Z`;
      });
      if (channel === "clock" && ch === ":") colon = glyph;
      else d += glyph;
      left += 6 * scale;
    }
    if (channel !== "clock") {
      for (let i = 0; i < Math.round(percent * .26); i++) bar += `M${42 + i*6} 99h5v7h-5Z`;
    }
    get("#dial-digits").setAttribute("d", d);
    get("#dial-colon").setAttribute("d", colon);
    get("#dial-meter").setAttribute("d", bar);
    get("#dial-foot").setAttribute("x", channel === "clock" ? 138 : 120);
    widget.setAttribute("aria-label", head + " " + value + " · " + foot + tr(" · 다음 채널", " · Next channel"));
  }

  function report(title, message) {
    if (audioError) message += tr(" 소리를 재생할 수 없습니다.", " Audio unavailable.");
    if (get(".broadcast strong").textContent !== title) get(".broadcast strong").textContent = title;
    if (get(".broadcast span").textContent !== message) get(".broadcast span").textContent = message;
  }

  function frame(row, index) {
    pet.style.backgroundPosition = (index * 100 / 7) + "% " + (row * 100 / 8) + "%";
  }

  function play(row) {
    clearTimeout(timer);
    const count = [6,8,8,4,5,8,6,6,6][row];
    let i = 0;
    function tick() {
      frame(row, i % count);
      if (++i < count * (row === 3 || row === 4 ? 2 : 1))
        timer = setTimeout(tick, row === 1 ? 90 : 140);
      else timer = setTimeout(rest, 240);
    }
    if (!inView || document.hidden) return;
    if (motion.matches) { frame(row, 2); return; }
    tick();
  }

  function rest() {
    frame(0, 0);
    if (motion.matches || !inView || document.hidden) return;
    timer = setTimeout(() => play([0, 4, 8, 3][Math.floor(Math.random()*4)]), 8000);
  }

  function render() {
    clearTimeout(timer);
    const active = inView && !document.hidden;
    const mode = ["clock", "pet"].includes(channel) ? channel : "tv";
    root.dataset.channel = channel;
    all("[data-mode]").forEach(b => b.setAttribute("aria-pressed", b.dataset.mode === mode));
    all("[data-panel]").forEach(p => p.hidden = p.dataset.panel !== mode);
    all("[data-sky]").forEach(b => b.setAttribute("aria-pressed", +b.dataset.sky === weather));
    get('[for="chance"] output').textContent = chance.value + "%";
    get('[for="temp"] output').textContent = temp.value + "°C";
    get("#demo-tip").textContent = mode === "pet" ? tr("끌어서 이동 · 눌러서 인사", "Drag to move · Tap to wave") :
      tr("끌어서 이동 · 눌러서 채널 전환", "Drag to move · Tap to switch");
    pet.hidden = mode !== "pet";
    sky.hidden = mode !== "clock";
    const remain = 100 - usage;
    switch (channel) {
      case "elapsed":
        dial(tr("시간 경과...", "LOADING..."), "60%", 60, tr("5시간 리셋까지 02:00", "5H RESET IN 02:00"));
        report("ON AIR", tr("5시간 중 3시간이 지났습니다. 사용량은 잔여 채널에서 따로 확인하세요.",
          "Three hours into a five-hour window. Switch to remaining limits to see usage."));
        break;
      case "forecast":
        dial(tr("24시간 예보", "FORECAST 24H"), chance.value + "%", +chance.value, "DATA: CODEX-RESET.COM");
        if (forecast === "new") report("FORECAST", tr("70%에 도달해 예보 알림을 한 번 보냈어요. 실제 리셋은 아직 미정입니다.",
          "The 70% threshold triggered one forecast alert. The reset is still uncertain."));
        else if (forecast === "seen") report("FORECAST", tr("이번 주기에는 이미 알렸어요. 처음으로 돌아가면 다시 시험할 수 있습니다.",
          "Already alerted this cycle. Reset the demo to try again."));
        else report("FORECAST", tr("아직 70% 미만이에요. 확률을 높이면 이번 주기의 첫 예보 알림이 표시됩니다.",
          "Below 70%. Raise the odds to trigger the first forecast alert of this cycle."));
        break;
      case "watch": {
        const left = Math.max(0, deadline - Date.now());
        const seconds = Math.ceil(left / 1000);
        dial(tr("! 리셋 예고", "! RESET WATCH"), "00:0" + seconds, 100 - seconds * 20,
          left ? tr("예고까지 남은 시간", "DEMO COUNTDOWN") : tr("확정 대기 중", "AWAITING CONFIRMATION"));
        report("WATCH", left ? tr("예고를 5초로 줄여 재생 중입니다. 시간이 다 되면 어떻게 될까요?",
          "This sample watch lasts five seconds. What happens at zero?") :
          tr("예고 시각이 지났습니다. 확정음 버튼으로 리셋이 확인된 상황을 시험하세요.",
          "Time’s up. Still waiting for confirmation. Try the confirmed chime next."));
        if (left && active) timer = setTimeout(render, left - (seconds - 1) * 1000 + 5);
        break;
      }
      case "landed":
        dial(tr("리셋 확정!", "RESET LANDED!"), "100%", 100, tr("글로벌 리셋 확정", "GLOBAL RESET CONFIRMED"));
        report("LANDED", tr("전체 리셋이 확인됐어요. 이제 내 5시간 사용률을 다시 확인하세요.",
          "Global reset confirmed. Recheck the 5-hour usage to see what happened to this account."));
        break;
      case "remaining":
        dial(tr("5시간 잔여", "5H LEFT"), remain + "%", remain, tr("사용률 ", "USED ") + usage + "%");
        report("LIMITS", usage === 82 ? tr("사용률이 82%로 같아 18%가 남았습니다. 개인 충전 알림은 울리지 않아요.",
          "Usage is still 82%, leaving 18%. No personal refill alert.") : tr("현재 5시간 한도가 전부 남아 있습니다.", "All of the 5-hour allowance is available."));
        break;
      case "refill":
        dial(tr("5시간 충전", "5H REFILLED"), "100%", 100, tr("사용률 82% > 0%", "USAGE 82% > 0%"));
        report("REFILL", tr("사용률이 82%에서 0%로 줄었어요. 이제 내 5시간 한도 충전도 확인됐습니다.",
          "Usage fell from 82% to 0%. This confirms a personal refill."));
        break;
      case "clock": {
        const now = new Date();
        const date = now.toLocaleDateString(tr("ko-KR", "en-US"), { month: "short", day: "numeric", weekday: "short" });
        const time = now.toTimeString().slice(0, 5);
        sky.style.backgroundPosition = (weather * 100 / 3) + "% 0";
        dial(date.toUpperCase(), time, 0, temp.value + "°C  " + get(`[data-sky="${weather}"]`).textContent);
        report("CLOCK", tr("기기의 현지 시각입니다. 날씨와 기온은 직접 고른 예시입니다.",
          "Your local time with sample conditions. Try changing the weather."));
        if (active) timer = setTimeout(render, 60000 - now.getTime() % 60000);
        break;
      }
      case "pet":
        widget.setAttribute("aria-label", tr("펫에게 인사하기", "Wave to the pet"));
        report("PET", tr("원하는 동작을 눌러 보세요. TV로 돌아가면 예보와 한도를 확인할 수 있어요.",
          "Pick a move or tap your pet. Switch back to TV to check the forecast."));
        rest();
    }
  }

  function stopAudio() {
    all("audio").forEach(a => a.pause());
    audioError = false;
  }
  function tune(next) {
    stopAudio();
    channel = next;
    const screen = get(".dial");
    screen.classList.remove("tune");
    void screen.getBoundingClientRect();
    screen.classList.add("tune");
    render();
  }
  function turn(dir) {
    const index = personal.indexOf(channel);
    const start = index < 0 && dir < 0 ? 0 : index;
    tune(personal[(start + dir + personal.length) % personal.length]);
  }
  all("[data-mode]").forEach(b => b.onclick = () => {
    tune(b.dataset.mode === "tv" ? "forecast" : b.dataset.mode);
    if (channel === "pet") play(3);
  });
  all("[data-turn]").forEach(b => b.onclick = () => turn(+b.dataset.turn));
  chance.oninput = () => {
    if (+chance.value < 70) forecast = "low";
    else if (forecast === "low") {
      forecast = fired ? "seen" : "new";
      fired = true;
    }
    if (channel === "forecast") render(); else tune("forecast");
  };
  all("[data-alarm]").forEach(b => b.onclick = () => {
    const state = b.dataset.alarm;
    if (state === "watch") deadline = Date.now() + 5000;
    else { fired = false; chance.value = "62"; forecast = "low"; usage = 82; }
    tune(state);
    const audio = get("#" + state + "-audio");
    audio.currentTime = 0;
    audio.play().catch(error => {
      if (channel === state && error.name !== "AbortError") { audioError = true; render(); }
    });
  });
  all("[data-usage]").forEach(b => b.onclick = () => { usage = +b.dataset.usage; tune(usage ? "remaining" : "refill"); });
  all("[data-sky]").forEach(b => b.onclick = () => { weather = +b.dataset.sky; render(); });
  temp.oninput = render;
  all("[data-pose]").forEach(b => b.onclick = () => play(+b.dataset.pose));
  widget.onclick = e => {
    if (moved && e.detail !== 0) return;
    if (channel === "pet") play(3); else turn(1);
  };
  widget.onpointerdown = e => {
    if (!e.isPrimary || e.button !== 0) return;
    moved = false;
    drag = { id: e.pointerId, startX: e.clientX, startY: e.clientY, x, y };
    widget.setPointerCapture(e.pointerId);
  };
  widget.onpointermove = e => {
    if (drag?.id !== e.pointerId) return;
    const dx = e.clientX - drag.startX, dy = e.clientY - drag.startY;
    if (!moved && Math.hypot(dx, dy) < 5) return;
    moved = true;
    position(drag.x + dx / field.clientWidth, drag.y + dy / field.clientHeight);
  };
  widget.onlostpointercapture = () => { drag = null; };
  function position(px, py) {
    if (!field.clientWidth || !field.clientHeight) return;
    const clamp = (v, h) => Math.max(h, Math.min(1 - h, v));
    x = clamp(px, widget.offsetWidth / (2 * field.clientWidth));
    y = clamp(py, widget.offsetHeight / (2 * field.clientHeight));
    widget.style.left = (100 * x) + "%";
    widget.style.top = (100 * y) + "%";
  }
  widget.onkeydown = e => {
    const delta = {ArrowUp: [0,-1], ArrowDown: [0,1], ArrowLeft: [-1,0], ArrowRight: [1,0]}[e.key];
    if (delta) { e.preventDefault(); position(x + delta[0] / 10, y + delta[1] / 10); }
  };
  new ResizeObserver(() => position(x, y)).observe(field);
  function reset() {
    position(.5, .5);
    chance.value = "62"; forecast = "low"; fired = false; usage = 82;
    weather = 0; temp.value = "18";
    tune("forecast");
  }
  get("#demo-reset").onclick = reset;
  document.addEventListener("resetcast-language", render);
  motion.addEventListener("change", render);
  function visibility() {
    if (document.hidden || !inView) { clearTimeout(timer); stopAudio(); }
    else render();
  }
  document.addEventListener("visibilitychange", visibility);
  new IntersectionObserver(([entry]) => { inView = entry.isIntersecting; visibility(); }).observe(root);
  reset();
})();
