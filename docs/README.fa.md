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
  <a href="README.cs.md">Čeština</a> ·
  <a href="README.ar.md">العربية</a> ·
  <b>فارسی</b> ·
  <a href="README.zh-Hant.md">中文（繁體）</a>
</p>

<p align="center" dir="rtl"><b>یک گوشی اندرویدی قدیمی را به پنل کنترل رومیزی برای رایانه خود تبدیل کنید.</b><br>
وضعیت رایانه و نشست‌های کدنویسی هوش مصنوعی را پایش کنید، موسیقی را کنترل کنید و با لمس از طریق USB یا Wi-Fi فرمان بدهید.</p>

<p align="center">
  <a href="https://soyarthurac.github.io/RevBox/"><b>آزمایش پیش‌نمایش زنده</b></a> ·
  <a href="https://github.com/soyarthurac/RevBox/releases/latest"><b>دانلود</b></a>
</p>

<p align="center"><img src="hero-1.0.png" width="900" alt="سه گوشی اندروید در حال نمایش صفحات خودکارسازی، خانه و برنامه‌ریز RevBox"></p>

## امکانات

- پردازنده (CPU)، پردازنده گرافیکی (GPU)، حافظه، دیسک‌ها، شبکه و پردازش‌های در حال اجرا را زیر نظر بگیرید.
- نشست‌های Claude و Codex، محدودیت‌های استفاده هوش مصنوعی، بازبینی‌های GitHub و وضعیت CI را دنبال کنید.
- میانبرها و ماکروها را اجرا کنید، صداها را ترکیب کنید و OBS را از طریق Control Deck کنترل کنید.
- ساعت‌ها، آب‌وهوا، تقویم‌ها، یادداشت‌ها، رسانه و کنترل‌های Home Assistant را نمایش دهید.
- صفحات و ویجت‌های خود را در ویرایشگر دیداری بچینید و تغییرات را پیش از ذخیره به‌صورت زنده ببینید.

<table>
<tr><td align="center"><img src="screenshots/theme-win11.png" alt="Windows 11"><br><b>Windows 11</b></td><td align="center"><img src="screenshots/theme-macos.png" alt="macOS"><br><b>macOS</b></td></tr>
<tr><td align="center"><img src="screenshots/theme-liquidglass.png" alt="Liquid Glass"><br><b>Liquid Glass</b></td><td align="center"><img src="screenshots/theme-oneui.png" alt="One UI"><br><b>One UI</b></td></tr>
<tr><td align="center"><img src="screenshots/theme-harmonyos.png" alt="HarmonyOS"><br><b>HarmonyOS</b></td><td align="center"><img src="screenshots/theme-hyperos.png" alt="HyperOS"><br><b>HyperOS</b></td></tr>
</table>

## شروع سریع

به یک گوشی با Android 5.0 یا بالاتر (ترجیحاً Android 6 یا بالاتر) و یک رایانه پشتیبانی‌شده نیاز دارید. زمان اجرای ‎.NET درون بسته ایجنت گنجانده شده است.

### ۱. نصب ایجنت رایانه

در Windows 10 یا 11 نسخه x64، این دستور را در PowerShell اجرا کنید.

```powershell
irm https://raw.githubusercontent.com/soyarthurac/RevBox/main/setup.ps1 | iex
```

در Linux یا macOS، این دستور را با حساب کاربری عادی خود اجرا کنید.

```sh
curl -fsSL https://raw.githubusercontent.com/soyarthurac/RevBox/main/setup.sh | bash
```

نصب‌کننده چک‌سام نسخه را بررسی کرده و صفحه تنظیمات را باز می‌کند. همچنین می‌تواند برنامه گوشی را از طریق USB نصب کند. برای به‌روزرسانی یا تعمیر با حفظ تنظیمات و دستگاه‌های جفت‌شده، دوباره اجرا کنید.

### ۲. اتصال گوشی

صفحه تنظیمات را از آیکون کنار ساعت در نوار وظیفه ویندوز باز کنید یا به نشانی زیر بروید: <http://127.0.0.1:27765>

- از طریق USB، اشکال‌زدایی USB را روی گوشی روشن کرده، کابل داده را وصل کنید و اجازه دسترسی رایانه را بدهید. برنامه را از نصب‌کننده یا دکمه «نصب برنامه گوشی» در ویرایشگر تنظیمات نصب کنید.
- از طریق Wi-Fi، فایل APK آخرین نسخه را نصب کنید. Wi-Fi را در تنظیمات ایجنت روشن کنید، سپس ذخیره و دوباره راه‌اندازی کنید. گزینه «جفت کردن گوشی با Wi-Fi» را بزنید، کد QR را اسکن کرده و تطابق کد را روی هر دو دستگاه تأیید کنید.

## حریم خصوصی و امنیت

RevBox گوشی و رایانه شما را به‌طور مستقیم به هم متصل می‌کند، نیازی به حساب کاربری ندارد و هیچ داده تله‌متری ارسال نمی‌کند. علاوه بر یکپارچه‌سازی‌های اختیاری که تنها با سرویس‌های تنظیم‌شده توسط خودتان ارتباط برقرار می‌کنند، برنامه به‌صورت داخلی مختصات شهر انتخابی را برای نمایش آب‌وهوا به Open-Meteo می‌فرستد و برای بررسی نسخه‌های جدید به GitHub متصل می‌شود.
## مستندات

- [نصب، امضا و عیب‌یابی](SETUP.md)
- [راهنمای کاربری و فهرست ویجت‌ها](GUIDE.md)
- [پوسته‌ها، فونت‌ها و سفارشی‌سازی ظاهر](APPEARANCE.md)
- [راهنمای Control Deck](CONTROL-DECK.md)
- [توسعه و آزمون](DEVELOPMENT.md)
- [سیاست حفظ حریم خصوصی](../PRIVACY.md)
- [تاریخچه تغییرات](../CHANGELOG.md)

## Credits

RevBox is built on **[PhoneBox](https://github.com/ersinkoc/phonebox)**, created by
**[Ersin KOÇ](https://github.com/ersinkoc)** together with the PhoneBox contributors. RevBox would not exist without
their work: most of what it does comes from PhoneBox.

- **Original project and author:** PhoneBox, by Ersin KOÇ ([@ersinkoc](https://github.com/ersinkoc)) and the
  [PhoneBox contributors](https://github.com/ersinkoc/phonebox/graphs/contributors).
- **RevBox developer:** Arthur ([@soyarthurac](https://github.com/soyarthurac)), who builds RevBox on PhoneBox's
  base: its own name, icon and ports, the Microsoft To Do widget, app logos on shortcuts, the Home page and more.

Both are free software under the [MIT License](../LICENSE). The original copyright notice is kept in it.

## مجوز

[RevBox تحت مجوز MIT منتشر شده است.](../LICENSE)
