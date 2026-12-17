<p align="center"><img src="brand/revbox-logo.png" width="180" alt="RevBox"></p>

<h1 align="center">RevBox</h1>

<p align="center">
  <a href="../README.md">English</a> ·
  <a href="README.tr.md">Türkçe</a> ·
  <a href="README.de.md">Deutsch</a> ·
  <a href="README.fr.md">Français</a> ·
  <a href="README.es.md">Español</a> ·
  <a href="README.it.md">Italiano</a> ·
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
  <b>Čeština</b> ·
  <a href="README.ar.md">العربية</a> ·
  <a href="README.fa.md">فارسی</a> ·
  <a href="README.zh-Hant.md">中文（繁體）</a>
</p>

<p align="center"><b>Proměňte starý telefon s Androidem v ovládací panel pro počítač.</b><br>
Stav počítače, relace programování s AI, hudba a dotykové ovládání přes USB nebo Wi-Fi.</p>

<p align="center">
  <a href="https://soyarthurac.github.io/RevBox/"><b>Vyzkoušejte živé demo</b></a> ·
  <a href="https://github.com/soyarthurac/RevBox/releases/latest"><b>Stáhnout</b></a>
</p>

<p align="center"><img src="hero-1.0.png" width="900" alt="RevBox zobrazující stránky automatizace, domova a plánovače na třech telefonech Android"></p>

## Co můžete dělat

- Sledovat využití procesoru, grafické karty a paměti, disky, síť a běžící procesy.
- Sledovat relace Claude a Codex, limity AI, revize na GitHubu a stav CI.
- Spouštět zkratky a makra, ovládat zvuk a OBS pomocí Control Decku.
- Zobrazit hodiny, počasí, kalendáře, poznámky, média a ovládací prvky Home Assistant.
- Vytvářet stránky a widgety ve vizuálním editoru a prohlížet si změny před uložením.

<table>
<tr><td align="center"><img src="screenshots/theme-win11.png" alt="Windows 11"><br><b>Windows 11</b></td><td align="center"><img src="screenshots/theme-macos.png" alt="macOS"><br><b>macOS</b></td></tr>
<tr><td align="center"><img src="screenshots/theme-liquidglass.png" alt="Liquid Glass"><br><b>Liquid Glass</b></td><td align="center"><img src="screenshots/theme-oneui.png" alt="One UI"><br><b>One UI</b></td></tr>
<tr><td align="center"><img src="screenshots/theme-harmonyos.png" alt="HarmonyOS"><br><b>HarmonyOS</b></td><td align="center"><img src="screenshots/theme-hyperos.png" alt="HyperOS"><br><b>HyperOS</b></td></tr>
</table>

## Rychlý start

Používejte telefon Android 5.0 nebo novější (doporučeno je Android 6 nebo novější) a podporovaný počítač.Agent obsahuje runtime .NET.

### 1. Instalace desktopového agenta

Ve Windows 10/11 x64 spusťte následující příkaz v PowerShellu.

```powershell
irm https://raw.githubusercontent.com/soyarthurac/RevBox/main/setup.ps1 | iex
```

V Linuxu nebo macOS spusťte příkaz pod svým běžným uživatelským účtem.

```sh
curl -fsSL https://raw.githubusercontent.com/soyarthurac/RevBox/main/setup.sh | bash
```

Instalační skript ověří kontrolní součet vydání a otevře nastavení. Umí také nainstalovat mobilní aplikaci přes USB. Opětovným spuštěním aktualizujete nebo opravíte instalaci a zachováte nastavení i spárování.

### 2. Připojení telefonu

Otevřete stránku nastavení z panelu Windows nebo navštivte níže uvedenou adresu. <http://127.0.0.1:27765>

- USB. V telefonu zapněte ladění USB, připojte datový kabel a povolte připojení počítače. Aplikaci nainstalujte skriptem nebo příslušným tlačítkem v nastavení.
- Wi-Fi. Nainstalujte APK z nejnovějšího vydání. V nastavení agenta zapněte Wi-Fi, změnu uložte a agenta restartujte. Vyberte párování přes Wi-Fi, naskenujte QR kód a zkontrolujte, že obě zařízení zobrazují stejný potvrzovací kód.

## Ochrana soukromí a bezpečnost

RevBox propojuje telefon a počítač přímo. Nevyžaduje účet a neodesílá telemetrii. Některé volitelné widgety se připojují ke službám, které nastavíte.

## Dokumentace

- [Instalace, podepisování a řešení problémů](SETUP.md)
- [Uživatelská příručka a galerie widgetů](GUIDE.md)
- [Motivy, písma a náhled](APPEARANCE.md)
- [Průvodce Control Deck](CONTROL-DECK.md)
- [Vývoj a testy](DEVELOPMENT.md)
- [Ochrana osobních údajů |](../PRIVACY.md)
- [Changelog](../CHANGELOG.md)

## Credits

RevBox is built on **[PhoneBox](https://github.com/ersinkoc/phonebox)**, created by
**[Ersin KOÇ](https://github.com/ersinkoc)** together with the PhoneBox contributors. RevBox would not exist without
their work: most of what it does comes from PhoneBox.

- **Original project and author:** PhoneBox, by Ersin KOÇ ([@ersinkoc](https://github.com/ersinkoc)) and the
  [PhoneBox contributors](https://github.com/ersinkoc/phonebox/graphs/contributors).
- **RevBox developer:** Arthur ([@soyarthurac](https://github.com/soyarthurac)), who builds RevBox on PhoneBox's
  base: its own name, icon and ports, the Microsoft To Do widget, app logos on shortcuts, the Home page and more.

Both are free software under the [MIT License](../LICENSE). The original copyright notice is kept in it.

## Licence

[RevBox je vydán pod licencí MIT.](../LICENSE)
