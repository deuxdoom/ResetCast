<p align="center">
  <img src="brand/hero.png" width="420" alt="ResetCast, a small blue retro TV showing a loading bar">
</p>

<h1 align="center">ResetCast</h1>

<p align="center">
  <b>Reset forecasts, on air.</b><br>
  A tiny retro TV for your Windows desktop that tells you when Codex usage limits reset,<br>
  then checks that <i>your</i> limits actually came back.
</p>

<p align="center">
  <a href="https://github.com/deuxdoom/ResetCast/releases"><b>Download</b></a> ·
  <a href="https://deuxdoom.github.io/ResetCast/">Website</a> ·
  <a href="README.ko.md">한국어</a>
</p>

<p align="center">
  <img alt="Windows 10 1903+ and 11" src="https://img.shields.io/badge/Windows-10%201903%2B%20%7C%2011-4C8DDB">
  <img alt="Single exe, about 100 KB" src="https://img.shields.io/badge/single%20exe-~100%20KB-13233B">
  <img alt="Zero dependencies" src="https://img.shields.io/badge/dependencies-0-2E9E6A">
  <img alt="MIT license" src="https://img.shields.io/badge/license-MIT-F2642D">
</p>

## Why ResetCast?

A global reset announcement does not mean your own account has refilled yet. ResetCast follows public reset signals and your personal 5-hour and weekly limits on one small screen. When a reset lands, it rereads your limits and shows which windows actually dropped.

Forecasts, heads-ups and confirmations each get their own screen and sound, so a probability never looks like a promise.

![Six TV screens drawn by the real renderer. The numbers are examples.](brand/widget.png)

## Signals at a glance

| Screen | Meaning |
|---|---|
| **ON AIR** | Time elapsed toward your next personal reset. Hover for actual usage. |
| **FORECAST** | The chance of a reset within 24 hours. By default, one alert per cycle at 70% or higher. |
| **WATCH** | Countdown to an announced reset window. Shows `--:--` when no time was announced. |
| **LANDED** | A global reset is confirmed. The footer shows how your usage changed. Click to dismiss. |
| **REFILL** | Your own usage actually dropped. The full bar means the check finished, not that 100% is left. |
| **NO SIGNAL** | Nothing to report. A `*` marks a value that is stale or follows a failed check. |

The three lights show, from left to right, the global signal, the 5-hour window and the weekly window.

> [!IMPORTANT]
> A forecast, or a countdown reaching zero, never triggers a confirmed alert. Confirmation always comes from fresh data.

For your personal limits, ResetCast checks again 20 seconds after each window's scheduled reset. If usage has not dropped yet, it retries after 30, 60 and 120 seconds, then every 120 seconds. After 10 minutes without a measured drop, it marks the window unconfirmed instead of alerting.

## Highlights

- **About 100 KB, one file.** No installer and no third-party packages. It runs on the .NET Framework 4.8 that ships with Windows 10 1903+ and Windows 11.
- **Global and personal on one TV.** Hover for exact local times, usage and the last check of each window.
- **No repeat alarms.** Each alert is recorded once, so restarts and wake-ups never replay old news. A reset that happened before the first launch only becomes a baseline.
- **Resilient.** It rechecks after sleep, clock changes and network recovery. When a check fails, the last value stays on screen with a `*`.
- **Private by default.** Personal limits come from the local Codex CLI. The standard build never reads your credentials and never sends usage or account details to third-party sites.
- **Polite polling.** It requests codex-reset.com at most once a minute, backs off on `429` and `5xx`, honors `Retry-After` and credits the source on screen.
- **Chiptune alerts.** Two short synthesized chimes and Windows notifications. Each can be turned off.

## Install

1. Download `ResetCast.exe` from [Releases](https://github.com/deuxdoom/ResetCast/releases). If no release is published yet, [build from source](#build-from-source).
2. Compare `Get-FileHash .\ResetCast.exe -Algorithm SHA256` with `SHA256SUMS.txt` of the same version. Builds are not code-signed yet, so SmartScreen may warn on the first launch.
3. Put the exe in any folder and open it. Sign in to the [Codex CLI](https://developers.openai.com/codex/cli/) to see your personal limits. Global signals work without it.

## Use

| Action | Result |
|---|---|
| **Drag** | Move the TV. It snaps to screen edges and remembers its position on each monitor. |
| **Click** | Cycle ON AIR, FORECAST and your remaining limits. It returns after 30 seconds. On a global screen, the footer opens the [data source](https://codex-reset.com/). |
| **Double-click** or **F5** | Refresh now. Global requests still follow the server's pacing. |
| **Right-click** | Change size, always on top, sound, Windows notifications, forecast threshold and startup, or quit. The tray icon has the same menu. |
| **Notifications → Preview watch sound / Preview reset sound** | Play the heads-up and landing chimes. No alert is sent and the alert history stays unchanged. |

## Settings

Settings live in `%APPDATA%\ResetCast\settings.ini`. Close the app before editing the file.

```ini
Size=100
TopMost=true
Sound=true
WindowsNotifications=true
ForecastAlerts=true
ForecastThreshold=70
CodexKeepAlive=false
```

- `Size` accepts `75`, `100` or `150`.
- `CodexPath` can point to a trusted Codex CLI executable by absolute path.
- By default the CLI child process exits after each read. `CodexKeepAlive=true` keeps one connection open.
- For portable mode, put a blank `ResetCast.ini` next to the exe and reopen it. Settings, state and logs then stay in that folder.

## Extras edition

`ResetCast-Extras.exe` also runs on its own and shares settings with the standard build, so run only one of them at a time. Verify it with `SHA256SUMS-Extras.txt`.

| Feature | How to use |
|---|---|
| [Korean TV titles](brand/widget-ko.png) | On by default on Korean Windows. Toggle it from the right-click menu or with `KoreanScreen=true`. |
| Direct usage read | `WhamFallback=true`. Only when the CLI read fails, it reads the token from the local auth file and queries a private API. |
| Phone alerts | Subscribe to a long random topic in the ntfy app, then set `Ntfy=true` and `NtfyTopic=<topic>` on separate lines. Topics use letters, digits, `_` and `-`, up to 64 characters. |

Both network options are off by default. **Anyone who knows your ntfy.sh topic can read these alerts.** Only public forecasts, heads-ups and confirmations are sent. Read [SECURITY.md](SECURITY.md) before turning them on.

## Desktop pet

The [ResetCast pet](brand/pets/resetcast) is a TV character with 9 animations. Unzip `ResetCast-Pet.zip` and load `pet.json` with its transparent sprite sheet in a compatible client. See the [official pet guide](https://learn.chatgpt.com/docs/pets). The pet reacts to work status, while live quota data still comes from the Windows widget.

## Build from source

You need Windows, the .NET SDK 8 or later and the .NET Framework 4.8 Targeting Pack. Run from the repository root in PowerShell.

```powershell
.\tools\verify.ps1            # standard build, self-test and checksums
.\tools\verify.ps1 -Extras    # Extras build
.\bin\verified\release\ResetCast.exe
```

The script runs `--selftest` and scenario tests against the samples in [docs/fixtures](docs/fixtures). After the standard build, open `bin\verified\ResetCast-Preview.html` to try the pet animations and both chimes offline.

## Data sources and credits

- Global reset alerts, forecasts and service status: [codex-reset.com](https://codex-reset.com/). Screens that show its data say `DATA: CODEX-RESET.COM`.
- After 30 minutes without fresh data, ResetCast checks the last announcement time on [OpenTheRank](https://opentherank.com/codex-reset/) every 15 minutes. `OTR REPORT` is a reference only and never triggers a confirmed alert.
- Personal limits come from the locally installed Codex CLI.
- The landing chime adapts the last notes of [“Win Jingle”](https://opengameart.org/content/win-jingle) by Fupi (CC0). The Extras build embeds a subset of [Galmuri](https://github.com/quiple/galmuri) (OFL 1.1).

See [NOTICE](NOTICE) for details and [SECURITY.md](SECURITY.md) for data flow and storage.

## License

[MIT](LICENSE). ResetCast is an independent project and is not affiliated with or endorsed by OpenAI. "Codex" is a trademark of OpenAI.
