<p align="center"><img src="brand/revbox-logo.png" width="180" alt="Icona RevBox"></p>

<h1 align="center">RevBox</h1>

<p align="center">
  <a href="../README.md">English</a> ·
  <a href="README.tr.md">Türkçe</a> ·
  <a href="README.de.md">Deutsch</a> ·
  <a href="README.fr.md">Français</a> ·
  <a href="README.es.md">Español</a> ·
  <b>Italiano</b> ·
  <a href="README.pt.md">Português</a> ·
  <a href="README.pt-BR.md">Português (Brasil)</a> ·
  <a href="README.ro.md">Română</a> ·
  <a href="README.nl.md">Nederlands</a> ·
  <a href="README.pl.md">Polski</a> ·
  <a href="README.ru.md">Русский</a> ·
  <a href="README.el.md">Ελληνικά</a> ·
  <a href="README.vi.md">Tiếng Việt</a> ·
  <a href="README.zh.md">中文 (简体)</a> ·
  <a href="README.ja.md">日本語</a> ·
  <a href="README.ko.md">한국어</a> ·
  <a href="README.id.md">Bahasa Indonesia</a> ·
  <a href="README.th.md">ไทย</a> ·
  <a href="README.uk.md">Українська</a> ·
  <a href="README.hi.md">हिन्दी</a> ·
  <a href="README.cs.md">Čeština</a> ·
  <a href="README.ar.md">العربية</a> ·
  <a href="README.fa.md">فارسی</a> ·
  <a href="README.zh-Hant.md">中文（繁體）</a>
</p>

<p align="center"><b>Trasforma un vecchio smartphone Android in un pannello da scrivania per il tuo computer.</b><br>
Statistiche del PC, sessioni di coding IA, musica e controlli touch via USB o Wi-Fi.<br>
Windows, Linux e macOS. Nessun root, nessun account RevBox e nessun servizio cloud.</p>

<p align="center">
  <a href="https://soyarthurac.github.io/RevBox/"><b>Prova la demo live</b></a> ·
  <a href="https://github.com/soyarthurac/RevBox/releases/latest"><b>Scarica</b></a> ·
  <a href="#avvio-rapido"><b>Avvio rapido</b></a>
</p>

<p align="center">
  <a href="https://github.com/soyarthurac/RevBox/actions/workflows/build.yml"><img src="https://github.com/soyarthurac/RevBox/actions/workflows/build.yml/badge.svg" alt="Stato build"></a>
  <a href="https://github.com/soyarthurac/RevBox/releases/latest"><img src="https://img.shields.io/github/v/release/soyarthurac/RevBox?label=release" alt="Ultima versione"></a>
  <img src="https://img.shields.io/badge/Windows%20%C2%B7%20Linux%20%C2%B7%20macOS-.NET%2010-512bd4" alt="Windows, Linux, macOS; .NET 10">
  <img src="https://img.shields.io/badge/Android-5%2B-3ddc84" alt="Android 5+">
  <a href="../LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="Licenza MIT"></a>
</p>

<p align="center"><img src="hero-1.0.png" width="900" alt="RevBox su tre telefoni"><br>
<sub>Layout di esempio con dati dimostrativi.</sub></p>

<table>
<tr><td align="center"><img src="screenshots/theme-win11.png" alt="Windows 11"><br><b>Windows 11</b></td><td align="center"><img src="screenshots/theme-macos.png" alt="macOS"><br><b>macOS</b></td></tr>
<tr><td align="center"><img src="screenshots/theme-liquidglass.png" alt="Liquid Glass"><br><b>Liquid Glass</b></td><td align="center"><img src="screenshots/theme-oneui.png" alt="One UI"><br><b>One UI</b></td></tr>
<tr><td align="center"><img src="screenshots/theme-harmonyos.png" alt="HarmonyOS"><br><b>HarmonyOS</b></td><td align="center"><img src="screenshots/theme-hyperos.png" alt="HyperOS"><br><b>HyperOS</b></td></tr>
</table>

RevBox abbina un'**app Android** a schermo intero a un piccolo **agente desktop**. Progetta il tuo pannello nell'editor visivo browser: **167 widget**, **35 modelli**, più pagine e anteprima live.

## Cosa puoi fare

| Utilizzo | Cosa appare sul telefono |
|---|---|
| **Monitoraggio PC** | CPU, GPU, RAM, dischi, rete e ping; grafici, dettagli GPU e gestione processi |
| **Coding IA** | Quote Claude, Codex e Antigravity; sessioni locali Claude Code e Codex; review GitHub e stato CI |
| **Controlli touch** | Scorciatoie app e URL, macro; audio, microfono, media, OBS e sistema tramite [Control Deck](CONTROL-DECK.md) |
| **Uso quotidiano** | In riproduzione, radio internet, orologi, meteo, calendari, note, liste, pomodoro e timer |
| **Automazione** | Webhook, notifiche, Home Assistant e regole reattive |

## Avvio rapido

### 1. Installa l'agente desktop

**Windows 10/11 x64** (PowerShell):

```powershell
irm https://raw.githubusercontent.com/soyarthurac/RevBox/main/setup.ps1 | iex
```

**Linux o macOS**:

```sh
curl -fsSL https://raw.githubusercontent.com/soyarthurac/RevBox/main/setup.sh | bash
```

Le impostazioni si aprono su <http://127.0.0.1:27765>. Vedi la [guida all'installazione](SETUP.md).

### 2. Collega il telefono

| USB | Solo Wi-Fi |
|---|---|
| Abilita **Opzioni sviluppatore → Debug USB** e collega il cavo. | Installa l'APK dall'[ultima versione](https://github.com/soyarthurac/RevBox/releases/latest), attiva **Wi-Fi & Tailscale** e scansiona il codice QR. |

### 3. Personalizza

Apri <http://127.0.0.1:27765>, scegli un modello in **Pagine**, disponi i widget sulla griglia 12×6 e clicca su **Salva**.

## Documentazione

| Guida | Contenuto |
|---|---|
| [Installazione e connessioni](SETUP.md) | Opzioni, USB, Wi-Fi, Tailscale, aggiornamenti e risoluzione problemi |
| [Guida utente](GUIDE.md) | Modelli, widget, integrazioni IA, editor, webhook e regole |
| [Aspetto](APPEARANCE.md) | Font, superfici, preimpostazioni e anteprima |
| [Control Deck](CONTROL-DECK.md) | Audio, media, OBS, scorciatoie e attività |
| [Sviluppo](DEVELOPMENT.md) | Architettura, demo locale, build e test |
| [Privacy](../PRIVACY.md) | Connessioni in uscita e sicurezza |

## Credits

RevBox is built on **[PhoneBox](https://github.com/ersinkoc/phonebox)**, created by
**[Ersin KOÇ](https://github.com/ersinkoc)** together with the PhoneBox contributors. RevBox would not exist without
their work: most of what it does comes from PhoneBox.

- **Original project and author:** PhoneBox, by Ersin KOÇ ([@ersinkoc](https://github.com/ersinkoc)) and the
  [PhoneBox contributors](https://github.com/ersinkoc/phonebox/graphs/contributors).
- **RevBox developer:** Arthur ([@soyarthurac](https://github.com/soyarthurac)), who builds RevBox on PhoneBox's
  base: its own name, icon and ports, the Microsoft To Do widget, app logos on shortcuts, the Home page and more.

Both are free software under the [MIT License](../LICENSE). The original copyright notice is kept in it.

## Licenza

[MIT](../LICENSE)
