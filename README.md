<h1 align="center" id="top">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="brand/readme-logo-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="brand/readme-logo-light.svg">
  <img src="brand/readme-logo-light.svg" width="560" alt="ResetCast">
</picture>
</h1>

<div align="center">

**Codex usage-limit resets, on a tiny retro TV**<br>
Forecast · Heads-up · Confirmed · Your own refill

<a href="https://github.com/deuxdoom/ResetCast/releases/latest"><img src="https://img.shields.io/badge/Download-Windows-4C8DDB?style=for-the-badge&labelColor=2f353a" alt="Download for Windows"></a>
<a href="https://deuxdoom.github.io/ResetCast/?lang=en#preview"><img src="https://img.shields.io/badge/Try%20the%20TV-F2642D?style=for-the-badge" alt="Try the interactive demo"></a>
<a href="https://deuxdoom.github.io/ResetCast/"><img src="https://img.shields.io/badge/Website-2f353a?style=for-the-badge&logo=github&logoColor=white" alt="Website"></a>
<a href="README.ko.md"><img src="https://img.shields.io/badge/%ED%95%9C%EA%B5%AD%EC%96%B4-README-F7D9B5?style=for-the-badge&labelColor=2f353a" alt="한국어 README"></a>

<a href="brand/widget.png?raw=true"><img src="brand/widget.png" width="880" alt="Six ResetCast TV screens: loading toward the next reset, 24-hour forecast, reset watch countdown, reset landed, 5-hour refill and no signal"></a><br>
<sub>Six screens drawn by the real renderer · the numbers are examples</sub>

<p align="center">
  <a href="https://github.com/deuxdoom/ResetCast/releases/latest"><img src="https://img.shields.io/github/v/release/deuxdoom/ResetCast?sort=semver&style=flat&logo=github&logoColor=white&label=RELEASE&labelColor=2f353a&color=4C8DDB" alt="Latest release"></a>
  <a href="https://github.com/deuxdoom/ResetCast/releases"><img src="https://img.shields.io/github/downloads/deuxdoom/ResetCast/total?style=flat&logo=github&logoColor=white&label=DOWNLOADS&labelColor=2f353a&color=7DB5F0" alt="Total downloads"></a>
  <img src="https://img.shields.io/badge/PLATFORM-WINDOWS%2010%201903%2B%20%7C%2011-0078d4?style=flat&logo=windows&logoColor=white&labelColor=2f353a" alt="Platform: Windows 10 1903+ and 11">
  <img src="https://img.shields.io/badge/SINGLE%20EXE-~185%20KiB-F2642D?style=flat&labelColor=2f353a" alt="Single exe, about 185 KiB">
  <a href="#license"><img src="https://img.shields.io/badge/LICENSE-MIT-45F0A2?style=flat&labelColor=2f353a" alt="MIT license"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/C%23-.NET%20FRAMEWORK%204.8-512BD4?style=flat&labelColor=2f353a" alt="C# and .NET Framework 4.8">
  <img src="https://img.shields.io/badge/DEPENDENCIES-0-45F0A2?style=flat&labelColor=2f353a" alt="Zero dependencies">
  <img src="https://img.shields.io/badge/RENDER-PIXEL%20TV%205%C3%977-5FE3FF?style=flat&labelColor=2f353a" alt="Pixel TV renderer with a 5×7 font">
  <a href="https://codex-reset.com/"><img src="https://img.shields.io/badge/DATA-CODEX--RESET.COM-FFB23E?style=flat&labelColor=2f353a" alt="Data: codex-reset.com"></a>
  <a href="https://developers.openai.com/codex/cli/"><img src="https://img.shields.io/badge/PERSONAL-CODEX%20CLI-13233B?style=flat&labelColor=2f353a" alt="Personal limits from the Codex CLI"></a>
</p>

<a href="#quick-start"><img src="https://img.shields.io/badge/QUICK%20START-F2642D?style=flat" alt="Quick start"></a>
<a href="#screens"><img src="https://img.shields.io/badge/SCREENS-2f353a?style=flat" alt="Screens"></a>
<a href="#how-it-works"><img src="https://img.shields.io/badge/HOW%20IT%20WORKS-2f353a?style=flat" alt="How it works"></a>
<a href="#controls"><img src="https://img.shields.io/badge/CONTROLS-2f353a?style=flat" alt="Controls"></a>
<a href="#settings"><img src="https://img.shields.io/badge/SETTINGS-2f353a?style=flat" alt="Settings"></a>
<a href="#updates"><img src="https://img.shields.io/badge/UPDATES-2f353a?style=flat" alt="Updates"></a>
<a href="#pet"><img src="https://img.shields.io/badge/PET%20MODE-2f353a?style=flat" alt="Pet mode"></a>
<a href="#faq"><img src="https://img.shields.io/badge/FAQ-2f353a?style=flat" alt="FAQ"></a>

</div>

A global reset announcement does not mean your own account has refilled yet. ResetCast puts public reset signals and your personal 5-hour and weekly limits on one small screen in the corner of your desktop. When a reset lands, it rereads your limits and shows which windows actually came back.

| I want to | Start here |
| --- | --- |
| Know when limits reset | [Quick start](#quick-start) → [Screens](#screens) |
| Check that *my* limits came back | [How it works](#how-it-works) |
| Tune alerts and sounds | [Controls](#controls) · [Settings](#settings) |
| Keep alerts while the TV is hidden | [Hide to tray](#controls) |
| Get alerts on my phone | [Optional connections](#optional) |
| Keep a pet instead of a TV | [Pet mode](#pet) |
| Move to a new version | [Updates](#updates) |

<a id="quick-start"></a>

## 🚀 Quick start

**You need**　Windows 10 1903+ or 11 · .NET Framework 4.8 (built in) · [Codex CLI](https://developers.openai.com/codex/cli/) for personal limits

1. Download **ResetCast.exe** from the [latest release](https://github.com/deuxdoom/ResetCast/releases/latest) and put it in a writable folder you control. On first launch it creates `ResetCast.ini` in the same folder.
2. Compare `Get-FileHash .\ResetCast.exe -Algorithm SHA256` with `SHA256SUMS.txt` of the same version. Builds are not code-signed yet, so SmartScreen may warn on the first launch.
3. Open the app. You may see the desk clock while the TV loads reset data. Sign in to the Codex CLI to see your own limits. Global alerts work without it.
4. The TV first appears near the bottom right of your main screen. Drag it anywhere and it remembers the position next time. Right-click for size, sounds, alerts and **Run at sign-in**.

If you see the .NET prompt, choose **Open download page**, install the **Runtime** from [Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48) and reopen ResetCast. If you already have 4.8 or later, check Windows Update and repair options.

<a id="screens"></a>

## 📺 Screens

[Try the TV in your browser](https://deuxdoom.github.io/ResetCast/?lang=en#preview) · Slide the forecast up to 70%, play the chimes, then check what happens when usage stays at 82% or drops to zero. The pet and desk clock work here too. All account data is simulated. To try it locally, open `docs/index.html` in your browser.

| Screen | Meaning |
| --- | --- |
| **ON AIR** | How much of your current 5-hour or weekly limit window has elapsed. |
| **FORECAST** | The chance of a reset within 24 hours. By default, one alert per cycle at 70% or higher. |
| **WATCH** | Countdown to an announced reset window. Shows `--:--` when no time was announced. |
| **LANDED** | A global reset is confirmed. The footer shows how your usage changed. Click to dismiss. |
| **REFILL** | Your own usage actually dropped. The full bar means the check finished, not that 100% is left. |
| **NO SIGNAL** | Nothing to report. A `*` marks a value that is stale or follows a failed check. |

The three lights show, from left to right, the global signal, the 5-hour window and the weekly window. On Korean Windows the [TV speaks Korean](brand/widget-ko.png), along with menus and alerts.

<a id="how-it-works"></a>

## 🔁 How it works

```mermaid
flowchart LR
  F["FORECAST<br>24h odds"] --> W["WATCH<br>reset announced"]
  W --> L["LANDED<br>confirmed by data"]
  L --> R["REFILL<br>your usage dropped"]
  classDef forecast fill:#DDF0FF,stroke:#4C8DDB,color:#13233B
  classDef watch fill:#FFE9C2,stroke:#FFB23E,color:#13233B
  classDef landed fill:#D9FBE9,stroke:#2E9E6A,color:#13233B
  class F forecast
  class W watch
  class L,R landed
```

> [!IMPORTANT]
> A forecast, or a countdown reaching zero, never triggers a confirmed alert. Confirmation always comes from fresh data.

**WATCH STARTS** counts down to the start of the announced window. **WATCH ENDS** counts down to its deadline. The date and time below the bar show when the countdown ends. **RESET LANDED!** shows the actual reset time when the announcement includes it.

Reset times use the time zone of your selected weather city. For example, Seoul uses Korea Standard Time (`KST`). If you picked a city in an earlier version, the next weather update saves its time zone. Until a time zone is available, ResetCast uses your PC's time zone.

For your personal limits, ResetCast checks again 20 seconds after each window's scheduled reset. If usage has not dropped yet, it retries after 30, 60 and 120 seconds, then every 120 seconds. After 10 minutes without a measured drop, it marks the window unconfirmed instead of alerting.

<details>
<summary><b>Highlights</b>　why it stays on all day</summary>

- **About 185 KiB, one file.** No installer and no third-party packages. It runs on the .NET Framework 4.8 that ships with Windows 10 1903+ and Windows 11.
- **No repeat alarms.** Each alert is recorded once, so restarts and wake-ups never replay old news. A reset that happened before the first launch only becomes a baseline.
- **Resilient.** It rechecks after sleep, clock changes and network recovery. When a check fails, the last value stays on screen with a `*`.
- **Private by default.** Personal limits come from the local Codex CLI. ResetCast leaves authentication to the CLI unless you explicitly opt in to direct account reads.
- **Polite polling.** It requests codex-reset.com at most once a minute, backs off on `429` and `5xx`, honors `Retry-After` and credits the source on screen.
- **Chiptune alerts.** Two short synthesized chimes and Windows notifications. Each can be turned off.
- **Updates itself.** A TV-style window offers each new release. ResetCast checks the download's SHA-256 and version, swaps the file and restarts. If the new version does not start, the old one comes back.

</details>

<a id="controls"></a>

## 🖱️ Controls

Every 15 seconds the TV cycles through **elapsed time → 24-hour forecast → remaining limits → desk clock**. It skips unavailable channels. Hover or open a menu to pause. Reset alerts take priority.

<p align="center">
  <img src="docs/img/channels.png" width="840" alt="68% remaining for five hours and 47% for the week, a waving pet and the clock with date and temperature">
  <br><sub>Remaining limits · Pet mode · Desk clock with weather</sub>
</p>

If the clock appears first or you choose a weather location, it switches to the next available channel after five seconds. **Keep clock on** leaves it on screen. The colon between hours and minutes blinks once every two seconds.

| Action | Result |
| --- | --- |
| **Drag** | Move the TV. It snaps to screen edges and remembers its position on each monitor. |
| **Click** | Hold the next channel for 30 seconds before returning to automatic display. On a global screen, the footer opens the [data source](https://codex-reset.com/). |
| **Double-click** · `F5` | Refresh now. Global requests still follow the server's pacing. |
| **Right-click** | Size, **Always on top**, **Pet mode**, sound, Windows notifications, forecast threshold, **Run at sign-in**, **About ResetCast** (version, GitHub and update check) and **Exit**. The tray icon has the same menu. |
| **Hide to tray** | Right-click the TV or tray icon and choose **Hide to tray**. Animations stop while limit checks and alerts continue. Click the tray icon or right-click it and choose **Show widget** to bring the TV back to its previous position. |
| **Channel rotation** | Watch and confirmation screens follow your selected interval (10, 15, 30 or 60 seconds). Active watches reappear in rotation. With **Off**, the watch stays up while active. Click to dismiss a confirmation. |
| **Idle antics** | Toggle idle animations independently of channel rotation. |
| **Desk clock** | Choose **Keep clock on** to show your PC’s time, date and weekday or **Include in rotation** to cycle through it. Use **Choose city…** to add temperature and weather. |
| **Notifications → Preview watch sound · Preview reset sound** | Play both chimes. No alert is sent and the alert history stays unchanged. |

<details>
<summary><b>See the menu and weather location picker</b></summary>

Right-click the TV and open **Desk clock → Choose city…**. Search for a city, pick a result and confirm your selection.

<p align="center">
  <img src="brand/menu.png" width="210" alt="Right-click menu with Hide to tray, Desk clock and About ResetCast">
  <img src="brand/city.png" width="436" alt="Weather location picker with a search result for Seoul">
</p>

</details>

<a id="settings"></a>

## ⚙️ Settings

ResetCast keeps its settings in `ResetCast.ini` beside the exe. Close the app before editing it. Alert history and logs stay in `%LOCALAPPDATA%\ResetCast`.

```ini
Size=100
TopMost=true
PetMode=false
ChannelSeconds=15
IdlePlay=true
ClockMode=rotate
Sound=true
WindowsNotifications=true
ForecastAlerts=true
ForecastThreshold=70
CodexKeepAlive=false
UpdateCheck=true
```

- `ClockMode` accepts `rotate`, `fixed` or `off`. Set `ChannelSeconds=0` to stop rotation or `IdlePlay=false` to disable idle animations.
- `Size` accepts `75`, `100` or `150`.
- `CodexPath` can point to a trusted Codex CLI executable by absolute path.
- By default the CLI child process exits after each read. `CodexKeepAlive=true` keeps one connection open.
- `UpdateCheck=false` stops the automatic release check. **About ResetCast → Check for updates** still works.

<a id="optional"></a>

<details>
<summary><b>Optional connections</b>　weather, direct usage reads and phone alerts are off by default</summary>

| Feature | How to use |
| --- | --- |
| Weather | Choose a city to get conditions from [Open-Meteo](https://open-meteo.com/). The clock checks every 15 minutes while visible. The [free service](https://open-meteo.com/en/pricing) is for non-commercial use. **Desk clock → Turn off weather** removes the saved city. |
| Direct usage read | `WhamFallback=true`. Only when the CLI read fails, it reads the token from the local auth file and queries a private API. |
| Phone alerts | Subscribe to a long random topic in the ntfy app, then set `Ntfy=true` and `NtfyTopic=<topic>` on separate lines. Topics use letters, digits, `_` and `-`, up to 64 characters. |

**Anyone who knows your ntfy.sh topic can read these alerts.** Only public forecasts, heads-ups and confirmations are sent. Read [SECURITY.md](SECURITY.md) before turning them on.

</details>

<a id="updates"></a>

## 🔄 Updates

Right-click the TV or tray icon and choose **About ResetCast → Check for updates**. The same window shows your version and links to GitHub.

<p align="center"><img src="brand/about.png" width="380" alt="About ResetCast showing the installed version, GitHub link and Check for updates button"></p>

ResetCast checks GitHub for a new release one minute after launch and once a day after that. When one is out, a TV-style window shows the version and what changed. A notice from the automatic check does not take focus from the app you are using.

<p align="center">
  <img src="brand/update.png" width="760" alt="Update window: a new version notice and the file swap in progress">
  <br>
  <sub>Example update from 1.0.1 to 1.0.2, showing the release notice and file replacement.</sub>
</p>

**Update now** runs four steps, shown by the lights under the progress bar.

| Step | What happens |
| --- | --- |
| **GET** | Downloads the new `ResetCast.exe` beside the current one. Closing the window here cancels the update. |
| **CHECK** | Continues only if the size and SHA-256 match what GitHub publishes and the product name and version match the release. |
| **SWAP** | Renames the running file to `ResetCast.exe.old` and puts the new one in its place. `ResetCast.ini`, alert history and the TV's position stay put. |
| **RESTART** | Starts the new version. Once its TV appears, the old one exits, the `.old` file is removed and the screen shows `UPDATED` for a minute. If it does not appear within 30 seconds, the previous file is restored. |

- **Later** asks again the next day. **About ResetCast → Check for updates** in the right-click menu checks right away.
- GitHub only receives the app name and version. To stop automatic checks, set `UpdateCheck=false` in [Settings](#settings).
- If the app folder is not writable, choose **Download page** and replace the file yourself.
- If the automatic restore fails, exit the app, copy `ResetCast.exe.old` to a separate folder, rename the copy to `ResetCast.exe` and run it.

<a id="pet"></a>

## 🐾 Pet mode

The TV sometimes follows a star, dozes, hums silently or peers through a magnifying glass. Right-click and choose **Pet mode** to watch it sprout legs and hop around. The pet waves when you hover. Click to see the numbers. Alerts and errors bring back the status screen automatically.

Choose **Save pet package…** to export the [nine animations](brand/pets/resetcast) as `ResetCast-Pet.zip`. Unzip it and load `pet.json` with its transparent sprite sheet in a compatible client. See the [official pet guide](https://learn.chatgpt.com/docs/pets).

<details>
<summary><b>See the sprite sheet</b>　9 animations</summary>

<img src="brand/pets/resetcast/spritesheet.png" width="480" alt="ResetCast pet sprite sheet with nine rows of TV character animations">

</details>

<a id="build"></a>

## 🛠️ Build from source

On Windows, install the .NET SDK 8 or later, the .NET Framework 4.8 SDK and Targeting Pack, and the Visual Studio **Desktop development with C++** tools (MSVC x86 and Windows SDK). Run from the repository root in PowerShell.

```powershell
.\tools\verify.ps1
.\dist\ResetCast.exe
```

The script packages the C# widget and the native Windows launcher that shows the .NET prompt. It runs `--selftest` and scenario tests with [sample data](docs/fixtures). You only need `dist\ResetCast.exe` to run the widget.

<a id="faq"></a>

## ❓ FAQ

<details>
<summary><b>How do I bring back a hidden TV?</b></summary>

Click the ResetCast icon in the Windows notification area. If you can't find the icon, run `ResetCast.exe` again. The existing widget returns to its previous position. Choosing **Exit** stops limit checks and alerts. The TV will be visible the next time you launch it.

</details>

<details>
<summary><b>The forecast reached 90%, but nothing happened.</b></summary>

A forecast is a probability, not an announcement. ResetCast alerts once per cycle when the 24-hour chance crosses your threshold (70% by default) and waits for data before it shows **LANDED**.

</details>

<details>
<summary><b>LANDED appeared, but my usage did not change.</b></summary>

A global reset can reach accounts at different times. After **LANDED**, ResetCast rereads your limits and the footer shows the change. **REFILL** appears only for a window whose usage actually dropped. After 10 minutes without a measured drop, the window is marked unconfirmed.

</details>

<details>
<summary><b>My personal limits do not show.</b></summary>

Sign in to the Codex CLI and make sure `codex` runs in a terminal. If the CLI lives somewhere unusual, set its absolute path in `CodexPath`. Global signals keep working without the CLI.

</details>

<details>
<summary><b>What does the <code>*</code> next to a number mean?</b></summary>

The latest check failed or the data is stale, so ResetCast keeps showing the last good value. It retries on its own and also right after sleep or network recovery.

</details>

<details>
<summary><b>Does ResetCast read my Codex token?</b></summary>

Not by default. Authentication stays with the Codex CLI. Only if you set `WhamFallback=true` and a CLI read fails does it read the local token. See [SECURITY.md](SECURITY.md).

</details>

<details>
<summary><b>How often does it contact codex-reset.com?</b></summary>

Never more than once a minute. It polls faster only around likely reset times and backs off on errors, so a typical hour stays well within the site's limit.

</details>

<details>
<summary><b>Windows shows a SmartScreen warning.</b></summary>

The executable is not code-signed yet. Make sure it came from the [official releases](https://github.com/deuxdoom/ResetCast/releases) and that its SHA-256 matches `SHA256SUMS.txt`.

</details>

<details>
<summary><b>How do I remove it?</b></summary>

Turn off **Run at sign-in** from the menu first, then choose **Exit**. Delete `ResetCast.exe` and `ResetCast.ini`, and the `%LOCALAPPDATA%\ResetCast` folder if you no longer need the history.

</details>

<a id="support"></a>

## 🤝 Support

[Bug reports and ideas](https://github.com/deuxdoom/ResetCast/issues) · [Changelog](changelog.md) · [Security policy](SECURITY.md) · [Website](https://deuxdoom.github.io/ResetCast/)

Include your Windows version, the ResetCast version and what the TV showed. Leave out tokens, account IDs and personal paths.

<a id="license"></a>

## 📜 License

**Copyright © 2026 deuxdoom and ResetCast contributors.**

| Item | Details |
| --- | --- |
| License | Open source · [MIT](LICENSE) |
| Use | Free to use, copy, modify and distribute, including commercially. |
| Notice | Keep the copyright notice and license text in copies. |
| Warranty | Provided as is, without warranty of any kind. |

| Credit | Source |
| --- | --- |
| Global reset alerts, forecasts and status | [codex-reset.com](https://codex-reset.com/) (`DATA: CODEX-RESET.COM` on screen) |
| Fallback announcement time | [OpenTheRank](https://opentherank.com/codex-reset/). `OTR REPORT` is a reference only and never confirms a reset. |
| Personal limits | The locally installed Codex CLI |
| Landing chime | Adapts the last notes of [“Win Jingle”](https://opengameart.org/content/win-jingle) by Fupi (CC0) |
| Korean pixel glyphs | A subset of [Galmuri](https://github.com/quiple/galmuri) (SIL OFL 1.1) |
| Menu icons | [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) by Microsoft (MIT) |
| Weather and cities | [Open-Meteo](https://open-meteo.com/) and [GeoNames](https://www.geonames.org/) |

See [NOTICE](NOTICE) for details and [SECURITY.md](SECURITY.md) for data flow and storage.

ResetCast is an independent project and is not affiliated with or endorsed by OpenAI. "Codex" is a trademark of OpenAI.

<p align="center"><a href="#top">↑ Back to top</a></p>
