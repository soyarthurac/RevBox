// Makes the README media from the demo (made-up data): page screenshots, the tour video (MP4 + GIF) and the hero image.
// Start the demo first (python tools/demo-server.py), then from tools/ui-tests:
//
//   node media.js shots nightstand planner overview   # docs/screenshots/<page>.png (780 x 360 at 2x; "overview" = all pages)
//   node media.js tour                                 # docs/tour-<v>.mp4 and .gif (needs ffmpeg)
//   node media.js settings dashboard                  # docs/screenshots/settings-editor.png (the layout editor)
//   node media.js hero                                 # docs/hero-<v>.png (1920 x 810; waits ~1.5 min so the charts fill)
//
//   node media.js shots home --theme win11 --file theme-win11   # a page in one theme, saved as docs/screenshots/theme-win11.png
//   node media.js hero left center right --themes macos,win11,liquidglass
//
// Options: --base http://127.0.0.1:27770/  --out <dir>  --name <v> (the file name suffix, default "new")
//          --theme <name> (the panel theme for shots and tour)  --file <name> (shots of one page: the file name)
//          --wait <s> (seconds on the page before a shot, default 3.5; longer fills the charts)
const { chromium } = require('@playwright/test');
const { execFileSync } = require('child_process');
const fs = require('fs');
const os = require('os');
const path = require('path');

const args = process.argv.slice(2);
const opt = (k, d) => { const i = args.indexOf('--' + k); return i >= 0 ? args.splice(i, 2)[1] : d; };
const BASE = opt('base', 'http://127.0.0.1:27770/');
const NAME = opt('name', 'new');
const DOCS = path.resolve(__dirname, '..', '..', 'docs');
const OUT = opt('out', DOCS);
const THEME = opt('theme', '');
const FILE = opt('file', '');
const WAIT = Number(opt('wait', '3.5')) * 1000;
const THEMES = opt('themes', '').split(',').filter(Boolean);
const EXEC = opt('chromium', process.env.REVBOX_CHROMIUM || '');
const [what, ...ids] = args;
const PANEL = new URL('panel/', BASE).href;
const ORDER = JSON.parse(fs.readFileSync(path.join(__dirname, '..', 'pages', 'demo.js'), 'utf8').match(/const PAGES = (\[[^\]]*\])/)[1].replace(/'/g, '"'));
const next = (frame, n) => frame.evaluate((n) => { for (let i = 0; i < n; i++) window.onAndroidKey('next'); }, n);
const indexOf = (id) => { const i = ORDER.indexOf(id); if (i < 0) throw new Error(`unknown page "${id}" (pages: ${ORDER.join(', ')})`); return i; };

/** The demo's saved storage with the display settings changed, to load into a new context. */
async function demoStorage(browser, display) {
  const prep = await browser.newContext({ viewport: { width: 780, height: 360 } });
  const p0 = await prep.newPage();
  await p0.goto(PANEL);
  await p0.waitForTimeout(2000);
  const storage = await p0.evaluate((d) => {
    const c = JSON.parse(localStorage.getItem('pb-demo-config'));
    c.display = { ...c.display, ...d };
    localStorage.setItem('pb-demo-config', JSON.stringify(c));
    return { ...localStorage };
  }, display);
  await prep.close();
  return storage;
}

/** A made-up forecast, so the media never depend on Open-Meteo (or say "Weather unavailable" offline). */
function forecast() {
  const day = new Date(); day.setHours(0, 0, 0, 0);
  const iso = (d) => new Date(d.getTime() - d.getTimezoneOffset() * 60_000).toISOString().slice(0, 16);
  const hours = Array.from({ length: 168 }, (_, i) => new Date(day.getTime() + i * 3_600_000));
  const temp = (h) => +(17 + 6 * Math.sin(((h % 24) - 9) / 24 * 2 * Math.PI) + (h / 24 | 0) % 3).toFixed(1);
  const days = Array.from({ length: 7 }, (_, i) => new Date(day.getTime() + i * 86_400_000));
  const codes = [1, 2, 3, 61, 2, 0, 1];
  return {
    timezone: Intl.DateTimeFormat().resolvedOptions().timeZone, utc_offset_seconds: -day.getTimezoneOffset() * 60,
    current: { time: iso(new Date()), temperature_2m: 22.4, apparent_temperature: 23.1, relative_humidity_2m: 58, weather_code: 1, is_day: 1 },
    hourly: { time: hours.map(iso), temperature_2m: hours.map((_, i) => temp(i)), weather_code: hours.map((_, i) => codes[(i / 24 | 0)]),
      precipitation_probability: hours.map((_, i) => (i / 24 | 0) === 3 ? 70 : 10), is_day: hours.map((d) => +(d.getHours() >= 7 && d.getHours() < 19)) },
    daily: { time: days.map((d) => iso(d).slice(0, 10)), weather_code: codes, temperature_2m_max: days.map((_, i) => 24 + i % 3),
      temperature_2m_min: days.map((_, i) => 14 + i % 2), precipitation_probability_max: days.map((_, i) => i === 3 ? 70 : 10),
      sunrise: days.map((d) => iso(new Date(d.getTime() + 6.9 * 3_600_000))), sunset: days.map((d) => iso(new Date(d.getTime() + 18.4 * 3_600_000))),
      daylight_duration: days.map(() => 41_000), uv_index_max: days.map(() => 6) },
  };
}

async function context(browser, options, display) {
  const ctx = await browser.newContext(options);
  await ctx.route('https://api.open-meteo.com/**', (r) => r.fulfill({ contentType: 'application/json', body: JSON.stringify(forecast()) }));
  await ctx.route('https://air-quality-api.open-meteo.com/**', (r) => r.fulfill({ contentType: 'application/json',
    body: JSON.stringify({ current: { european_aqi: 24, pm2_5: 6, pm10: 11, ozone: 58, nitrogen_dioxide: 9 } }) }));
  if (display && Object.keys(display).length) {
    const storage = await demoStorage(browser, display);
    await ctx.addInitScript((s) => { for (const [k, v] of Object.entries(s)) localStorage.setItem(k, v); }, storage);
  }
  return ctx;
}

async function shots(browser) {
  const ctx = await context(browser, { viewport: { width: 780, height: 360 }, deviceScaleFactor: 2 }, THEME ? { theme: THEME } : null);
  for (const id of ids) {
    const page = await ctx.newPage();
    await page.goto(PANEL);
    await page.waitForTimeout(3000);
    if (id === 'overview') await page.evaluate(() => window.openOverview());
    else await next(page, indexOf(id));
    await page.waitForTimeout(WAIT);
    const file = path.join(OUT, 'screenshots', (FILE && ids.length === 1 ? FILE : id) + '.png');
    await page.screenshot({ path: file });
    await page.close();
    console.log(file);
  }
}

async function tour(browser) {
  // a rule may switch at once in the recording: no touch grace, no minimum time between switches
  const storage = await demoStorage(browser, { touchGraceSec: 0, minDwellSec: 0, switchCountdownSec: 3, idleReturnSec: 0, ...(THEME ? { theme: THEME } : {}) });

  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'revbox-tour-'));
  const ctx = await browser.newContext({ viewport: { width: 780, height: 360 }, recordVideo: { dir, size: { width: 780, height: 360 } } });
  await ctx.addInitScript((s) => { for (const [k, v] of Object.entries(s)) localStorage.setItem(k, v); }, storage);
  const page = await ctx.newPage();
  const wait = (s) => page.waitForTimeout(s * 1000);
  const demo = (fn, arg) => page.evaluate(fn, arg);
  await page.goto(PANEL);
  await wait(3.5);                                                                  // Home
  for (const s of [2.6, 2.8, 2.8]) { await next(page, 1); await wait(s); }          // Dashboard, AI quotas, Sessions
  await demo(() => window.RevBoxDemo.emit('notify', { title: 'Build #143', text: 'main passed in 2m 48s', level: 'ok' }));
  await wait(3.2);
  await demo(() => window.RevBoxDemo.ask({ tool: 'Run a command', detail: 'git push origin main --force-with-lease', description: 'Push the rebased branch', project: 'api-gateway' }));
  await wait(3.2);
  await page.getByRole('button', { name: 'Allow' }).click();
  await wait(1.6);
  await next(page, 1); await wait(2.4);                                             // System
  await demo(() => window.RevBoxDemo.emit('goto', { page: 'music', rule: 'music', name: 'Spotify is playing', hold: false, priority: 2, countdown: 3 }));
  await wait(6.5);                                                                  // countdown, then Music
  for (const s of [2.6, 2.4, 2.4, 2.4, 2.4]) { await next(page, 1); await wait(s); } // Status, Ambient, World, Daily, Markets
  await demo(() => window.openOverview()); await wait(2.4);
  await page.locator('#ovGrid .ov-tile').nth(indexOf('automation')).click();
  await wait(3);
  for (const s of [3, 3, 2.6, 3]) { await next(page, 1); await wait(s); }           // Planner, Nightstand, Weekend, Deep work
  await next(page, 1); await wait(2.5);                                             // back to Home
  const video = await page.video().path();
  await ctx.close();

  const mp4 = path.join(OUT, `tour-${NAME}.mp4`), gif = path.join(OUT, `tour-${NAME}.gif`);
  execFileSync('ffmpeg', ['-v', 'error', '-y', '-ss', '0.6', '-i', video, '-c:v', 'libx264', '-preset', 'slow', '-crf', '20', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', '-an', mp4]);
  execFileSync('ffmpeg', ['-v', 'error', '-y', '-ss', '0.6', '-i', video, '-vf',
    'fps=8,split[a][b];[a]palettegen=max_colors=128:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle', gif]);
  fs.rmSync(dir, { recursive: true, force: true });
  console.log(mp4); console.log(gif);
}

async function heroScreens(browser, want) {
  // with a theme per phone each screen is its own page: themes live in the demo's shared storage
  const out = {};
  await Promise.all(Object.entries(want).map(async ([slot, id], i) => {
    const ctx = await context(browser, { viewport: { width: 780, height: 360 }, deviceScaleFactor: 2 }, { theme: THEMES[i] || THEMES[0] });
    const page = await ctx.newPage();
    await page.goto(PANEL);
    await page.waitForTimeout(3000);
    await next(page, indexOf(id));
    await page.waitForTimeout(60_000); // the charts fill up
    out[slot] = 'data:image/png;base64,' + (await page.screenshot()).toString('base64');
    await ctx.close();
  }));
  return out;
}

async function hero(browser) {
  const want = { left: ids[0] || 'automation', center: ids[1] || 'home', right: ids[2] || 'planner' };
  const shotsOf = THEMES.length ? await heroScreens(browser, want) : null;
  const page = await browser.newPage({ viewport: { width: 1920, height: 810 } });
  const phone = (cls, name) => shotsOf
    ? `<div class="phone ${cls}"><div class="screen"><img src="${shotsOf[name]}"></div></div>`
    : `<div class="phone ${cls}"><div class="screen"><iframe name="${name}" src="${PANEL}"></iframe></div></div>`;
  await page.setContent(`<!doctype html><html><head><style>
    html,body{margin:0;width:1920px;height:810px;overflow:hidden;background:#07070b}
    body{background:radial-gradient(ellipse 70% 60% at 50% 45%,#1d1530 0%,#0c0a14 55%,#07070b 100%);perspective:1800px}
    .phone{position:absolute;border-radius:46px;background:linear-gradient(145deg,#2a2a33,#121217);padding:26px 30px 26px 34px;box-shadow:0 0 0 2px #3a3a45 inset,0 40px 90px rgba(0,0,0,.7)}
    .phone::before{content:"";position:absolute;left:12px;top:50%;width:12px;height:12px;margin-top:-6px;border-radius:50%;background:#050507;box-shadow:0 0 0 2px #2c2c36}
    .screen{width:1120px;height:517px;border-radius:18px;overflow:hidden;background:#000}
    .screen iframe{width:780px;height:360px;border:0;transform:scale(1.4359);transform-origin:0 0}
    .screen img{width:1120px;height:517px;display:block}
    .c{left:50%;top:50%;transform:translate(-50%,-50%);z-index:2}
    .l,.r{top:150px;filter:brightness(.42) saturate(.85);z-index:1}
    .l{left:-560px;transform:rotateY(38deg) scale(.82);transform-origin:right center}
    .r{right:-560px;transform:rotateY(-38deg) scale(.82);transform-origin:left center}
  </style></head><body>${phone('l', 'left')}${phone('r', 'right')}${phone('c', 'center')}</body></html>`);
  await page.waitForTimeout(3500);
  if (!shotsOf) {
    for (const f of page.frames()) if (want[f.name()]) await next(f, indexOf(want[f.name()]));
    await page.waitForTimeout(95_000); // the charts fill up
  }
  const file = path.join(OUT, `hero-${NAME}.png`);
  await page.screenshot({ path: file });
  console.log(file);
}

async function settings(browser) {
  // the settings page and layout editor (1440 x 980 at 2x), on the page named by the first id (default: the second page)
  const ctx = await context(browser, { viewport: { width: 1440, height: 980 }, deviceScaleFactor: 2, colorScheme: 'dark' });
  const page = await ctx.newPage();
  await page.goto(new URL('settings/', BASE).href);
  await page.waitForTimeout(2500);
  const n = ids[0] ? indexOf(ids[0]) : 1;
  const row = page.locator('#pageTabs .ptab').nth(n);
  if (await row.count()) { await row.click(); await page.waitForTimeout(800); }
  const file = path.join(OUT, 'screenshots', (FILE || 'settings-editor') + '.png');
  await page.screenshot({ path: file });
  await ctx.close();
  console.log(file);
}

(async () => {
  const run = { shots, tour, hero, settings }[what];
  if (!run) { console.error('usage: node media.js shots <page>… | tour | hero [left center right]'); process.exit(2); }
  const browser = await chromium.launch(EXEC ? { executablePath: EXEC } : {});
  try { await run(browser); } finally { await browser.close(); }
})().catch((e) => { console.error(e); process.exit(1); });
