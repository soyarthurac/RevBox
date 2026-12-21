<p align="center"><a href="https://soyarthurac.github.io/RevBox/"><img src="docs/brand/revbox-banner.jpg" width="100%" alt="RevBox: your old Android phone, your new desk panel"></a></p>

<h1 align="center">RevBox</h1>

<p align="center"><sub>🌐 <b>English</b> ·
  <a href="docs/README.tr.md">Türkçe</a> ·
  <a href="docs/README.de.md">Deutsch</a> ·
  <a href="docs/README.fr.md">Français</a> ·
  <a href="docs/README.es.md">Español</a> ·
  <a href="docs/README.it.md">Italiano</a> ·
  <a href="docs/README.pt.md">Português</a> ·
  <a href="docs/README.pt-BR.md">Português (Brasil)</a> ·
  <a href="docs/README.ro.md">Română</a> ·
  <a href="docs/README.nl.md">Nederlands</a> ·
  <a href="docs/README.pl.md">Polski</a> ·
  <a href="docs/README.ru.md">Русский</a> ·
  <a href="docs/README.el.md">Ελληνικά</a> ·
  <a href="docs/README.vi.md">Tiếng Việt</a> ·
  <a href="docs/README.zh.md">中文 (简体)</a> ·
  <a href="docs/README.ja.md">日本語</a> ·
  <a href="docs/README.ko.md">한국어</a> ·
  <a href="docs/README.id.md">Bahasa Indonesia</a> ·
  <a href="docs/README.th.md">ไทย</a> ·
  <a href="docs/README.uk.md">Українська</a> ·
  <a href="docs/README.hi.md">हिन्दी</a> ·
  <a href="docs/README.cs.md">Čeština</a> ·
  <a href="docs/README.ar.md">العربية</a> ·
  <a href="docs/README.fa.md">فارسی</a> ·
  <a href="docs/README.zh-Hant.md">中文（繁體）</a></sub></p>

<p align="center">
  <a href="https://soyarthurac.github.io/RevBox/"><img src="https://img.shields.io/badge/▶_Live_demo-2979ff?style=for-the-badge" alt="Live demo"></a>
  <a href="https://github.com/soyarthurac/RevBox/releases/latest"><img src="https://img.shields.io/badge/⬇_Download-00b8f0?style=for-the-badge" alt="Download"></a>
  <a href="#-quick-start"><img src="https://img.shields.io/badge/⚡_Quick_start-0f172a?style=for-the-badge" alt="Quick start"></a>
</p>

<p align="center">
  <a href="https://github.com/soyarthurac/RevBox/releases/latest"><img src="https://img.shields.io/github/v/release/soyarthurac/RevBox?style=flat-square&label=release&color=2979ff" alt="Latest release"></a>
  <a href="https://github.com/soyarthurac/RevBox/actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/soyarthurac/RevBox/build.yml?style=flat-square&label=build" alt="Build status"></a>
  <img src="https://img.shields.io/badge/Windows_·_Linux_·_macOS-.NET_10-00b8f0?style=flat-square" alt="Windows, Linux, macOS; .NET 10">
  <img src="https://img.shields.io/badge/Android-5%2B-2979ff?style=flat-square" alt="Android 5+">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-0f172a?style=flat-square" alt="MIT license"></a>
</p>

<p align="center"><b>Turn an old Android phone into a desk panel for your computer.</b><br>
PC stats, AI coding sessions, music and touch controls over USB or Wi-Fi.<br>
Windows, Linux and macOS. No root, RevBox account or cloud service required.</p>

<p align="center"><sub>Based on <a href="https://github.com/ersinkoc/phonebox">PhoneBox</a> by <a href="https://github.com/ersinkoc">Ersin KOÇ</a> · RevBox by <a href="https://github.com/soyarthurac">Arthur (@soyarthurac)</a> · MIT License (see <a href="#-credits">Credits</a>)</sub></p>

<p align="center"><img src="docs/hero-1.0.png" width="900" alt="RevBox on three phones in the macOS, Windows 11 and Liquid Glass themes"><br>
<sub>Example layouts with demo data, in the macOS, Windows 11 and Liquid Glass themes.</sub></p>

RevBox pairs a full-screen **Android app** with a small **desktop agent**. Build your panel in a browser-based
visual editor: **178 widgets**, **37 templates**, multiple pages and a live preview. Connect several phones with
their own layouts, or switch one phone between paired computers.

## ✨ What you can do

<table>
<tr>
<td width="33%" valign="top">

### 📊 PC monitoring
CPU, GPU, RAM, disks, network and ping; charts, GPU details and process controls.

</td>
<td width="33%" valign="top">

### 🤖 AI coding
Claude, Codex, GitHub Copilot, Grok, Antigravity, Mistral Vibe and other quotas, reset times and burn-rate forecasts; local Claude Code, Codex, OpenCode and Cursor sessions (native and inside WSL), plus Grok, Antigravity, Pi, Gentle Shell, WorkBuddy, Vibe, Cline and Hermes sessions; GitHub reviews and CI status; a local LLM router (llama-swap).

</td>
<td width="33%" valign="top">

### 🎛️ Touch controls
App and URL shortcuts, key combinations and macros; application audio, microphone, media, OBS and system controls through [Control Deck](docs/CONTROL-DECK.md).

</td>
</tr>
<tr>
<td valign="top">

### ☀️ Everyday use
Now Playing, internet radio, clocks, weather, calendars, Slack mentions, prayer times, notes, checklists, pomodoro and timers.

</td>
<td valign="top">

### ⚡ Automation
Webhook values and notifications, MQTT, Home Assistant controls and dashboards, and rules that react to activity on the computer.

</td>
<td valign="top">

### 💼 Microsoft 365
Microsoft To Do, Outlook mail and calendar with a **Join** button, Teams presence and call controls, and Windows notifications forwarded to the phone.

</td>
</tr>
</table>

No Android phone at hand? Turn on the **browser panel** and open the panel in Safari on an iPhone or iPad, an old
tablet or any computer's browser over Wi-Fi or Tailscale, then add it to the home screen
([Browser panel](docs/GUIDE.md#browser-panel-any-phone-tablet-or-computer)).

Tap an AI session for its model, timing and token details. Opt in to Codex, Claude Code, OpenCode, Cursor, Pi, Gentle
Shell or WorkBuddy permission prompts to answer **Allow**, **Deny** (and **Always allow** for OpenCode) from the phone,
answer Claude Code's and OpenCode's questions, or reply to Claude Code when a turn ends. Optional
[CodexBar integration](docs/GUIDE.md#widgets) adds quota providers and a cost overview.


## 🎨 Themes

Pick a look in **Settings › Display › Theme**: six system-style themes and the colour themes, each with
your own wallpaper if you like.

| | |
|---|---|
| ![Windows 11 theme: clock, weather, media and PC stats](docs/screenshots/theme-win11.png) | ![macOS theme: gauges, media and shortcut keys](docs/screenshots/theme-macos.png) |
| **Windows 11** | **macOS** |
| ![Liquid Glass theme: now playing, clock and forecast](docs/screenshots/theme-liquidglass.png) | ![One UI theme: next meeting with a Join button, agenda, calendar and tasks](docs/screenshots/theme-oneui.png) |
| **Liquid Glass** | **One UI** |
| ![HarmonyOS theme: tasks, time progress, timers and a stopwatch](docs/screenshots/theme-harmonyos.png) | ![HyperOS theme: CPU, GPU, memory and network charts](docs/screenshots/theme-hyperos.png) |
| **HarmonyOS** | **HyperOS** |
| ![RevBox blue theme: AI coding sessions and GitHub](docs/screenshots/theme-revbox.png) | ![The settings page and visual layout editor](docs/screenshots/settings-editor.png) |
| **RevBox blue** | **Settings and layout editor** |

## 🚀 Quick start

You need an **Android 5+ phone** (Android 6 or later recommended) and a supported computer. USB uses a data cable and USB debugging; Wi-Fi pairing
works without either. Release agents include .NET, so you do not need to install the runtime.

### 1. Install the desktop agent

**Windows 10/11 x64 or Windows 11 ARM64** — paste into a normal PowerShell window:

```powershell
irm https://raw.githubusercontent.com/soyarthurac/RevBox/main/setup.ps1 | iex
```

**Linux or macOS** — run as your own user:

```sh
curl -fsSL https://raw.githubusercontent.com/soyarthurac/RevBox/main/setup.sh | bash
```

Setup downloads the latest release, checks its SHA-256 checksum, offers missing dependencies and start-at-login,
and opens the settings at <http://127.0.0.1:27765>. It can also install the Android app over USB.
Run setup again to update or repair the installation while keeping settings and pairings.

Read the scripts before running them: [Windows](setup.ps1) · [Linux/macOS](setup.sh).
The [installation guide](docs/SETUP.md) covers options, dependencies, install paths, troubleshooting and uninstalling.

### 2. Connect the phone

| USB | Wi-Fi only |
|---|---|
| Enable **Developer options → USB debugging**, connect a data cable and accept the phone's authorization prompt. Let setup install the app, or use **Install the phone app** under **Settings → General → Phone connection** (shown when the phone doesn't have it). | Install the APK from the [latest release](https://github.com/soyarthurac/RevBox/releases/latest). Wi-Fi is off by default: open the settings page (tray icon, or `http://127.0.0.1:27765`), turn on **General → Wi-Fi & Tailscale → Let the phone connect without the USB cable**, click **Save**, then **Restart to apply** at the top. Choose **Pair a phone over Wi-Fi**, scan the pairing QR code and confirm the matching check code. |
| Wakes and opens the panel on connection; supports app updates over adb. | No adb or developer options needed; tap the update notice on the panel to update the app over Wi-Fi. |

The phone app is not in any app store; it comes only from this repository's releases. It runs on Android 5.0 and
newer. An experimental iOS companion (SwiftUI, built from source with Xcode) is documented in
[ios/RevBox](ios/RevBox/README.md); it has no releases and does not implement the Android-only panel features.

For automatic USB/Wi-Fi fallback, enable Wi-Fi and connect the phone over USB once.
[Connection details and Tailscale setup →](docs/SETUP.md#wi-fi--tailscale)

### 3. Make it yours

Open <http://127.0.0.1:27765> (or double-click the Windows tray icon). Under **Pages**, choose a template, drag and
resize widgets, then **Save**. Use **Live preview** to see unsaved edits with live data.
Swipe, tap the page dots or use the phone's volume keys to move between pages.

<details>
<summary><b>Other installation methods</b></summary>

- **Manual download:** unzip the agent for your system from the [release page](https://github.com/soyarthurac/RevBox/releases/latest)
  and run it. Install the APK on the phone. Checksums and build provenance accompany the release assets.
- **From source:** see the [installation guide](docs/SETUP.md#other-ways-to-install) and [development guide](docs/DEVELOPMENT.md).

</details>

## 🗂️ Pages & templates

Start with Home, System, AI quotas, Sessions, Music, Planner, Automation or a Control Deck template, then adapt the
12 × 6 grid to your phone. Portrait and landscape layouts are supported. Smart Stack puts up to 12 widgets in one slot.

| Home | AI sessions |
|---|---|
| ![Clock, weather, media and PC metrics](docs/screenshots/home.png) | ![Coding sessions and GitHub activity](docs/screenshots/work.png) |
| **System** | **Layout editor** |
| ![CPU, GPU, memory and network charts](docs/screenshots/system.png) | ![Pages and widget settings in the visual editor](docs/screenshots/settings-editor.png) |

Screenshots use demo data. [Browse the template gallery and widgets](docs/GUIDE.md#pages--templates).
Change fonts, size, spacing, corners and surfaces globally or for one page or widget with the [appearance guide](docs/APPEARANCE.md).

## 💻 Platform support

| | Windows | Linux | macOS |
|---|---|---|---|
| Release builds | x64 / ARM64 (Windows 11) | x64 / ARM64, glibc | Apple silicon / Intel |
| CPU, RAM, disks, network, processes | ✓ | ✓ | ✓ |
| GPU data | Windows counters; NVIDIA via `nvidia-smi`; extra sensors via [LibreHardwareMonitor](docs/SETUP.md#librehardwaremonitor-on-windows) | NVIDIA / AMD; Intel clock | Apple silicon, when exposed by macOS; discrete AMD GPUs and eGPUs in Intel Macs |
| Media | System media sessions | `playerctl` | `nowplaying-cli`; Spotify / Music fallback |
| Volume | Native | `wpctl` / `pactl` | System output; availability varies by device |
| Agent interface | Tray icon + browser settings | Browser settings | Menu bar icon (RevBox.app) + browser settings |

Widgets depend on the host's hardware, installed tools and permissions. Advanced Control Deck features have
[their own platform requirements](docs/CONTROL-DECK.md). Windows on ARM requires Windows 11.
Musl Linux (such as Alpine) has no release build. See the [full compatibility table](docs/SETUP.md#what-works-where).

## 📚 Documentation

| Guide | Contents |
|---|---|
| [Installation and connections](docs/SETUP.md) | Setup options, warnings, manual and source installs, USB, Wi-Fi, Tailscale, updates, uninstall and troubleshooting |
| [User guide](docs/GUIDE.md) | Template gallery, widgets, AI integrations, editor, Claude Code prompts, webhooks and automation rules |
| [Appearance](docs/APPEARANCE.md) | Fonts, surfaces, presets, inheritance and live preview |
| [Control Deck](docs/CONTROL-DECK.md) | Audio, media, OBS, shortcuts, tasks, protocols, dependencies and platform limits |
| [Discord widget](docs/DISCORD.md) | Creating the Discord application, connecting it, controls and troubleshooting |
| [Slack widget](docs/SLACK.md) | Connecting Slack, what the widget shows and what stays private |
| [Home Assistant dashboard](docs/HOME-ASSISTANT.md) | Showing a Home Assistant dashboard on the panel, sign-in and addresses |
| [MQTT](docs/MQTT.md) | The broker connection, subscriptions, actions and the MQTT widget |
| [Klipper printers](docs/KLIPPER.md) | Snapmaker U1 and other Klipper printers with Moonraker, and the Klipper printer widget |
| [Bambu Lab printers](docs/BAMBU.md) | Connecting Bambu Lab printers on your network and the Bambu Lab printer widget |
| [OctoPrint printers](docs/OCTOPRINT.md) | OctoPi and other OctoPrint servers, and the OctoPrint printer widget |
| [TrueNAS and Unraid](docs/TRUENAS.md) | Reading a TrueNAS or Unraid server with a read-only API key, and the NAS widget |
| [Website status](docs/WEBSITES.md) | Checking your websites from the computer, the Website status widget and the "a website is down" rule |
| [Jellyfin](docs/JELLYFIN.md) | Connecting a Jellyfin server and the Jellyfin widget: now playing, continue watching and latest additions |
| [Steam widgets](docs/STEAM.md) | Steam friends and friend activity, and the Steam Web API key |
| [Gitea](docs/GITEA.md) | Pull requests on your own Gitea server: waiting for your review, your own with their CI state, and unread notifications; read-only |
| [Mail](docs/MAIL.md) | Unread counts of your IMAP accounts (counts only) |
| [Task board (Trello)](docs/TRELLO.md) | Your open Trello cards by due date, read-only |
| [WorkBuddy](docs/WORKBUDDY.md) | How far each WorkBuddy chat's task list has got and what its last turn changed, read from its own files |
| [Watch-style notifications](docs/WATCH-NOTIFICATIONS.md) | A full-screen page that shows a notification the way a smartwatch does |
| [Pet characters](docs/PET-CHARACTERS.md) | Drawing your own character for the Pet widget from PNG frames |
| [Community add-ons](docs/COMMUNITY-ADDONS.md) | Programs, extensions and characters other people made, with what each one sends outside your computer |
| [GitHub Copilot CLI](docs/COPILOT-CLI.md) | A Copilot CLI session's state on the panel, through its hooks and the webhook API |
| [QNAP NAS](docs/QNAP.md) | Running the agent in Container Station |
| [Development](docs/DEVELOPMENT.md) | Architecture, local demo, builds, tests, widget sources and isolated agent runs |
| [Contributing](CONTRIBUTING.md) | Contribution scope, review expectations, privacy and required checks |
| [Where a feature goes](docs/INTEGRATION-GUIDE.md) | For contributors: which widget, setting or file a new feature belongs in |
| [Roadmap](docs/ROADMAP.md) | What is planned, being built, open for a contributor or waiting |
| [Changelog](CHANGELOG.md) | Release history and unreleased changes |
| [Release checklist](docs/RELEASING.md) | Maintainer build, signing and publication workflow |

The [UMIDIGI BISON extras](extras/umidigi-bison) contain the reversible, no-root tune-up used on the original development phone.

## 🔒 Security & privacy

The desktop settings server listens on `127.0.0.1:27765`, or on the port saved under **System → Local port**. USB
reaches the agent through `adb reverse` on a loopback port of its own, over TLS pinned like Wi-Fi, with a key the
phone app makes and the agent reads over adb.
Optional Wi-Fi uses HTTPS on port 27766 with a pinned certificate and a paired key. Settings and pairing endpoints
stay local. The optional browser panel serves the panel there to browsers you pair with a one-time code, each with a
revocable key of its own in a secure cookie. The phone requests configured actions by ID; commands and integration credentials stay on the computer.

RevBox has no telemetry, analytics or accounts of its own. Optional widgets and integrations contact external
services for weather, quotas, GitHub and other data, and the agent checks GitHub for updates.
Supported public feeds can fall back through the agent over USB when the phone has no internet.
The [privacy policy](PRIVACY.md) lists outbound connections and how to disable them.
Read the [security details](docs/GUIDE.md#security--privacy). To report a vulnerability, follow [SECURITY.md](SECURITY.md).

## 🛠️ Development

The agent uses **.NET 10**; the Android app uses **Kotlin and a WebView** with plain JavaScript widgets. The
optional iOS app is SwiftUI + `WKWebView` and reuses the Android panel assets; see
[ios/RevBox/README.md](ios/RevBox/README.md).
For Android builds, install **JDK 17** and **Android SDK Platform 35** (the SDK the app is built with; the app itself
runs on Android 5.0, API 21, and later).
Preview the panel and editor from source with Python 3, using simulated data:

```sh
python tools/demo-server.py
```

Open <http://127.0.0.1:27770/panel/> or <http://127.0.0.1:27770/settings/>.
See [development commands](docs/DEVELOPMENT.md#development) for running the agent, building the APK and testing changes.
Contributions are welcome; start with [CONTRIBUTING.md](CONTRIBUTING.md).

## ⭐ Star History

<a href="https://www.star-history.com/#soyarthurac/RevBox&Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=soyarthurac/RevBox&type=Date&theme=dark">
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/svg?repos=soyarthurac/RevBox&type=Date">
    <img alt="Star history of soyarthurac/RevBox" src="https://api.star-history.com/svg?repos=soyarthurac/RevBox&type=Date">
  </picture>
</a>

## 🙌 Credits

RevBox is built on **[PhoneBox](https://github.com/ersinkoc/phonebox)**, created by
**[Ersin KOÇ](https://github.com/ersinkoc)** together with the PhoneBox contributors. RevBox would not exist without
their work: most of what it does comes from PhoneBox.

- **Original project and author:** PhoneBox, by Ersin KOÇ ([@ersinkoc](https://github.com/ersinkoc)) and the
  [PhoneBox contributors](https://github.com/ersinkoc/phonebox/graphs/contributors).
- **RevBox developer:** Arthur ([@soyarthurac](https://github.com/soyarthurac)), who builds RevBox on PhoneBox's
  base: its own name, icon and ports, the Microsoft To Do widget, app logos on shortcuts, the Home page and more.

Both are free software under the [MIT License](LICENSE). The original copyright notice is kept in it.

## 📄 License

[MIT](LICENSE)
