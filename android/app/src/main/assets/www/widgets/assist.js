import { API, PANEL_HEADERS, PREVIEW, api, bridge, cfg, h, haptic, keyButton, postJson, scrollBehavior, t, toast, tp, tpv } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';
import { dictationErrors, dictationSessions } from './dictation-session.js';

// ---------------------------------------------------------------- 1.0.2 widgets: For you, Project timer, Sensor chart, Scanner

const post = async (path, body, timeout = 15000) => {
  const ctl = new AbortController();
  const timer = setTimeout(() => ctl.abort(), timeout);
  try {
    const r = await fetch(API + path, { method: 'POST', signal: ctl.signal, cache: 'no-store',
      headers: { ...PANEL_HEADERS, ...(body === undefined ? {} : { 'Content-Type': 'application/json' }) }, body: body === undefined ? undefined : JSON.stringify(body) });
    const j = await r.json().catch(() => ({}));
    if (!r.ok) throw new Error(j.error || r.statusText || 'error');
    return j;
  } finally { clearTimeout(timer); }
};

// For you: the keys the computer has seen you use most at this hour with the app in front, changing through the day
W.foryou = {
  needs: ['tick', 'state'],
  create(box, { o }) {
    const count = Math.min(16, Math.max(2, Number(o.count) || 8));
    const cols = Math.min(8, Math.max(1, Number(o.columns) || 4));
    const grid = h('div', 'deck-grid');
    box.append(...(o.title === '' ? [] : [h('div', 'w-title', o.title || t('w.foryou.title'))]), grid);
    let shown = '';
    const load = async () => {
      let ids = [];
      try { ids = (await api('/foryou?count=' + count, 'GET', 4000)).ids || []; } catch (_) { return false; }
      const all = cfg.shortcuts || [];
      // until it has learned enough, the first keys fill the rest
      for (const s of all) { if (ids.length >= count) break; if (!ids.includes(s.id)) ids.push(s.id); }
      const keys = ids.map((id) => all.find((s) => s.id === id)).filter(Boolean);
      const sig = keys.map((k) => k.id).join(',');
      if (sig === shown) return;
      shown = sig;
      if (!keys.length) { grid.replaceChildren(h('div', 'empty', t('w.shortcutsWait'))); return; }
      grid.style.gridTemplateColumns = `repeat(${Math.min(cols, keys.length)}, 1fr)`;
      grid.style.gridTemplateRows = `repeat(${Math.ceil(keys.length / cols)}, 1fr)`;
      grid.replaceChildren(...keys.map((s) => keyButton(s, { label: o.showLabel !== false })));
    };
    const tick = every(60_000, load, 15_000);
    return { update: tick };
  },
};

// Project timer: tap a client or project to start its clock (and stop the one that ran), tap again to stop it; today's
// minutes beside each. Every stretch is kept on the computer and comes out as CSV for Excel (Settings › Project hours).
const fmtMin = (m) => (m >= 60 ? `${Math.floor(m / 60)} h ${String(Math.round(m % 60)).padStart(2, '0')}` : `${Math.round(m)} min`);
W.projtimer = {
  needs: ['tick'],
  create(box, { o }) {
    const projects = (Array.isArray(o.projects) && o.projects.length ? o.projects : ['Client A', 'Client B', 'Internal'])
      .map((p) => String(p).trim()).filter(Boolean).slice(0, 12);
    const list = h('div', 'pt-list');
    const head = h('div', 'w-title', o.title || t('w.projtimer.title'));
    box.append(head, list);
    let view = { running: null, since: 0, today: {} };
    const rows = projects.map((name) => {
      const time = h('span', 'pt-time', '');
      const b = h('button', 'pt-row', h('span', 'pt-dot'), h('span', 'pt-name', name), time);
      b.type = 'button';
      b.addEventListener('click', async () => {
        if (PREVIEW) return;
        haptic();
        try { view = await post('/timetrack/toggle?project=' + encodeURIComponent(name)); draw(); } catch (_) { toast(t('panel.pcNoAnswer'), 'err'); }
      });
      list.append(b);
      return { name, b, time };
    });
    const draw = () => {
      for (const r of rows) {
        const on = view.running === r.name;
        r.b.classList.toggle('on', on);
        r.b.setAttribute('aria-pressed', String(on));
        const min = view.today?.[r.name] || 0;
        r.time.textContent = min ? fmtMin(min) : '';
      }
    };
    const load = async () => {
      try { view = await api('/timetrack', 'GET', 4000); } catch (_) { return false; }
      draw();
    };
    const tick = every(30_000, load, 10_000);
    return { update: tick };
  },
};

// Sensor chart: one of the computer's readings over the last hour, 6 hours or day, from the agent's 24-hour memory
const SENSOR_UNITS = { cpu: '%', cpuTemp: '°C', gpu: '%', gpuTemp: '°C', gpuFan: '%', mem: '%', netDown: 'KB/s', netUp: 'KB/s' };
W.sensorchart = {
  needs: ['tick'],
  create(box, { o }) {
    const sensor = SENSOR_UNITS[o.sensor] ? o.sensor : 'cpuTemp';
    const minutes = [60, 360, 1440].includes(Number(o.minutes)) ? Number(o.minutes) : 60;
    const now = h('b', 'sc-now', '–');
    const range = h('small', 'sc-range', '');
    const svgNS = 'http://www.w3.org/2000/svg';
    const svg = document.createElementNS(svgNS, 'svg');
    svg.setAttribute('class', 'sc-svg');
    svg.setAttribute('viewBox', '0 0 240 100');
    svg.setAttribute('preserveAspectRatio', 'none');
    const area = document.createElementNS(svgNS, 'path'); area.setAttribute('class', 'sc-area');
    const line = document.createElementNS(svgNS, 'path'); line.setAttribute('class', 'sc-line');
    svg.append(area, line);
    const label = { cpu: t('w.sensorchart.cpu'), cpuTemp: t('w.sensorchart.cpuTemp'), gpu: t('w.sensorchart.gpu'), gpuTemp: t('w.sensorchart.gpuTemp'),
      gpuFan: t('w.sensorchart.gpuFan'), mem: t('w.sensorchart.mem'), netDown: t('w.sensorchart.netDown'), netUp: t('w.sensorchart.netUp') }[sensor];
    const span = minutes === 60 ? t('w.sensorchart.hour') : minutes === 360 ? t('w.sensorchart.hours6') : t('w.sensorchart.day');
    box.append(h('div', 'w-title', o.title || label, h('span', 'w-sub', span)), h('div', 'sc-head', now, range), svg);
    if (o.color) svg.style.setProperty('--sc', o.color);
    const load = async () => {
      let d;
      try { d = await api(`/history?sensor=${sensor}&minutes=${minutes}`, 'GET', 5000); } catch (_) { return false; }
      const vals = (d.values || []);
      const nums = vals.filter((v) => v != null);
      const unit = SENSOR_UNITS[sensor];
      if (!nums.length) { now.textContent = '–'; range.textContent = t('w.sensorchart.waiting'); line.setAttribute('d', ''); area.setAttribute('d', ''); return; }
      const lo = Math.min(...nums), hi = Math.max(...nums);
      const top = unit === '%' ? 100 : Math.max(hi * 1.1, 1), bottom = unit === '%' ? 0 : Math.max(0, lo * 0.9);
      const last = [...vals].reverse().find((v) => v != null);
      now.textContent = `${Math.round(last)} ${unit}`;
      range.textContent = `${t('w.sensorchart.min')} ${Math.round(lo)} · ${t('w.sensorchart.max')} ${Math.round(hi)}`;
      const n = Math.max(1, vals.length - 1);
      let dLine = '', started = false;
      vals.forEach((v, i) => {
        if (v == null) { started = false; return; }
        const x = (i / n) * 240, y = 100 - ((v - bottom) / (top - bottom || 1)) * 96 - 2;
        dLine += `${started ? 'L' : 'M'}${x.toFixed(1)},${y.toFixed(1)} `;
        started = true;
      });
      line.setAttribute('d', dLine);
      area.setAttribute('d', dLine ? `${dLine.replace(/^M/, 'M')} L240,100 L0,100 Z` : '');
    };
    const tick = every(minutes === 60 ? 15_000 : 60_000, load, 10_000);
    return { update: tick };
  },
};

// Scanner: photos of a sheet, cropped to the paper and evened out like a scan, sent to the computer as one PDF in the
// Files widget's folder. The crop finds the bright paper against a darker table; the corners can be fine-tuned by the
// photo taken again if it missed.
const MAX_SIDE = 2000;
function loadImage(src) {
  return new Promise((ok, fail) => { const img = new Image(); img.onload = () => ok(img); img.onerror = fail; img.src = src; });
}
/** The box of the paper in a picture: the rows and columns that are mostly brighter than the picture's average. */
export function paperBox(gray, w, hgt) {
  let sum = 0;
  for (let i = 0; i < gray.length; i++) sum += gray[i];
  const mean = sum / gray.length, cut = Math.min(250, mean + 12);
  const rowHit = (y) => { let n = 0; for (let x = 0; x < w; x++) if (gray[y * w + x] > cut) n++; return n > w * 0.35; };
  const colHit = (x) => { let n = 0; for (let y = 0; y < hgt; y++) if (gray[y * w + x] > cut) n++; return n > hgt * 0.35; };
  let top = 0, bottom = hgt - 1, left = 0, right = w - 1;
  while (top < hgt / 2 && !rowHit(top)) top++;
  while (bottom > hgt / 2 && !rowHit(bottom)) bottom--;
  while (left < w / 2 && !colHit(left)) left++;
  while (right > w / 2 && !colHit(right)) right--;
  // nothing clear found (a white sheet on a white table): keep the whole picture
  if (right - left < w * 0.3 || bottom - top < hgt * 0.3) return { x: 0, y: 0, w, h: hgt };
  return { x: left, y: top, w: right - left + 1, h: bottom - top + 1 };
}
async function scanPage(src, mode) {
  const img = await loadImage(src);
  const k = Math.min(1, MAX_SIDE / Math.max(img.naturalWidth, img.naturalHeight));
  const W0 = Math.round(img.naturalWidth * k), H0 = Math.round(img.naturalHeight * k);
  // a small copy to find the paper
  const sk = 200 / Math.max(W0, H0), sw = Math.max(1, Math.round(W0 * sk)), sh = Math.max(1, Math.round(H0 * sk));
  const small = document.createElement('canvas'); small.width = sw; small.height = sh;
  const sc = small.getContext('2d'); sc.drawImage(img, 0, 0, sw, sh);
  const px = sc.getImageData(0, 0, sw, sh).data, gray = new Uint8Array(sw * sh);
  for (let i = 0; i < gray.length; i++) gray[i] = (px[i * 4] * 299 + px[i * 4 + 1] * 587 + px[i * 4 + 2] * 114) / 1000;
  const b = paperBox(gray, sw, sh);
  const cx = Math.round(b.x / sk), cy = Math.round(b.y / sk), cw = Math.round(b.w / sk), ch = Math.round(b.h / sk);
  const out = document.createElement('canvas'); out.width = cw; out.height = ch;
  const oc = out.getContext('2d');
  oc.drawImage(img, cx / k, cy / k, cw / k, ch / k, 0, 0, cw, ch);
  if (mode !== 'color') {
    // a scan's look: grey, the paper made white and the ink dark (levels stretched between the darkest and brightest few %)
    const data = oc.getImageData(0, 0, cw, ch), d = data.data, hist = new Uint32Array(256);
    for (let i = 0; i < d.length; i += 4) { const g = (d[i] * 299 + d[i + 1] * 587 + d[i + 2] * 114) / 1000 | 0; d[i] = g; hist[g]++; }
    const total = d.length / 4; let acc = 0, lo = 0, hi = 255;
    for (let v = 0; v < 256; v++) { acc += hist[v]; if (acc > total * 0.02) { lo = v; break; } }
    acc = 0; for (let v = 255; v >= 0; v--) { acc += hist[v]; if (acc > total * 0.25) { hi = v; break; } }
    const span = Math.max(16, hi - lo);
    for (let i = 0; i < d.length; i += 4) { const g = Math.max(0, Math.min(255, ((d[i] - lo) * 255) / span)); d[i] = d[i + 1] = d[i + 2] = g; }
    oc.putImageData(data, 0, 0);
  }
  return out.toDataURL('image/jpeg', 0.85);
}
W.scanner = {
  needs: [],
  create(box, { o }) {
    const pages = [];
    const thumbs = h('div', 'scan-thumbs');
    const state = h('small', 'scan-state', t('w.scanner.hint'));
    const take = h('button', 'scan-btn', '📷 ' + t('w.scanner.take'));
    const send = h('button', 'scan-btn primary', '📄 ' + t('w.scanner.send'));
    take.type = send.type = 'button';
    box.append(h('div', 'w-title', o.title || t('w.scanner.title')), thumbs, h('div', 'scan-actions', take, send), state);
    const draw = () => {
      thumbs.replaceChildren(...pages.map((src, i) => {
        const img = h('img'); img.src = src; img.alt = tpv('Page {n}', { n: i + 1 });
        const x = h('button', 'scan-x', '×'); x.type = 'button'; x.setAttribute('aria-label', t('panel.dismiss'));
        x.addEventListener('click', () => { pages.splice(i, 1); draw(); });
        return h('div', 'scan-thumb', img, x);
      }));
      send.disabled = !pages.length;
      state.textContent = pages.length ? tpv('{n} page(s) ready', { n: pages.length }) : t('w.scanner.hint');
      if (pages.length) thumbs.lastChild?.scrollIntoView?.({ behavior: scrollBehavior(), inline: 'end', block: 'nearest' });
    };
    const add = async (src) => {
      state.textContent = t('w.scanner.working');
      try { pages.push(await scanPage(src, o.mode)); } catch (_) { toast(t('w.scanner.failed'), 'err'); }
      draw();
    };
    window.onScanPhoto = (json) => {
      let d = {};
      try { d = JSON.parse(json); } catch (_) {}
      if (d.jpeg) add('data:image/jpeg;base64,' + d.jpeg); else toast(t('w.scanner.failed'), 'err');
    };
    const input = h('input'); input.type = 'file'; input.accept = 'image/*'; input.setAttribute('capture', 'environment'); input.hidden = true;
    input.addEventListener('change', () => { const f = input.files?.[0]; input.value = ''; if (f) add(URL.createObjectURL(f)); });
    box.append(input);
    take.addEventListener('click', () => {
      if (PREVIEW) return;
      haptic();
      if (bridge?.scanPhoto) bridge.scanPhoto(); else input.click();
    });
    send.addEventListener('click', async () => {
      if (!pages.length || PREVIEW) return;
      haptic();
      send.disabled = true; state.textContent = t('w.scanner.sending');
      try {
        const j = await postJson('/scan', { pages: pages.map((p) => p.slice(p.indexOf(',') + 1)) }, 60_000);
        pages.length = 0; draw();
        toast(tpv('Saved on the computer: {name}', { name: j.saved || '' }), 'ok');
      } catch (e) { toast(e.message || t('panel.pcNoAnswer'), 'err'); draw(); }
    });
    draw();
    return {};
  },
};

// Meeting copilot: the phone listens (its speech recognizer, started again after each sentence) and writes down what it
// hears, or you paste a transcript; "Summarize" asks Claude with your own key on the computer for a summary, the
// agreements and the tasks, and each task goes to Microsoft To Do with one tap. Nothing is kept after the widget closes.
W.copilot = {
  needs: [],
  create(box, { o }) {
    const can = !!(bridge && bridge.listen && bridge.canListen);
    const title = h('div', 'w-title', o.title || t('w.copilot.title'));
    const listen = h('button', 'cp-btn main', can ? t('w.copilot.listen') : t('w.copilot.paste'));
    const sum = h('button', 'cp-btn', t('w.copilot.summarize'));
    const clear = h('button', 'cp-btn', t('w.copilot.clear'));
    const text = h('textarea', 'cp-text');
    text.placeholder = t('w.copilot.placeholder');
    text.spellcheck = false;
    const out = h('div', 'cp-out');
    box.append(title, h('div', 'cp-row', listen, sum, clear), text, out);
    let alive = true, session = 0, on = false;
    const lang = String(o.language || '').trim();
    const start = () => {
      if (!alive || !on || !bridge.canListen()) { stop(); return; }
      session = bridge.listen(lang, false) || 0;
      if (!session) { stop(); return; }
      dictationSessions.set(session, (kind, said, id) => {
        if (!alive || id !== session) return;
        if (kind === 'final' || kind === 'error') {
          dictationSessions.delete(id);
          if (kind === 'final' && said.trim()) { text.value += (text.value && !text.value.endsWith('\n') ? ' ' : '') + said.trim(); text.scrollTop = text.scrollHeight; }
          session = 0;
          // a permission problem stops it; silence or "no match" just listens again
          if (kind === 'error' && /permission|unavailable/.test(said)) { stop(); toast(t(dictationErrors[said] || 'w.dictate.unavailable'), 'err'); return; }
          if (on) setTimeout(start, 250);
        }
      });
    };
    const stop = () => {
      on = false;
      if (session) { try { bridge.cancelListening(session); } catch (_) {} dictationSessions.delete(session); session = 0; }
      listen.classList.remove('on');
      listen.textContent = t('w.copilot.listen');
    };
    listen.addEventListener('click', () => {
      haptic();
      if (!can) { text.focus(); return; }
      if (on) { stop(); return; }
      on = true; listen.classList.add('on'); listen.textContent = t('w.copilot.stop');
      start();
    });
    clear.addEventListener('click', () => { haptic(); text.value = ''; out.replaceChildren(); });
    const addTask = async (btn, task) => {
      btn.disabled = true;
      try { await post('/copilot/todo?title=' + encodeURIComponent(task)); btn.textContent = '✓'; }
      catch (e) { btn.disabled = false; toast(e.message || t('panel.pcNoAnswer'), 'err'); }
    };
    sum.addEventListener('click', async () => {
      haptic();
      const said = text.value.trim();
      if (said.length < 20) { toast(t('w.copilot.tooShort'), 'err'); return; }
      sum.disabled = true;
      out.replaceChildren(h('div', 'empty', t('w.copilot.working')));
      try {
        const j = await postJson('/copilot/summary', { text: said }, 90_000);
        const parts = [];
        if (j.summary) parts.push(h('div', 'cp-h', t('w.copilot.summary')), h('p', 'cp-p', j.summary));
        if (j.decisions?.length) parts.push(h('div', 'cp-h', t('w.copilot.decisions')), h('ul', 'cp-ul', ...j.decisions.map((d) => h('li', '', d))));
        if (j.tasks?.length) {
          const rows = j.tasks.map((task) => {
            const b = h('button', 'cp-add', '+ To Do');
            b.addEventListener('click', () => { haptic(); addTask(b, task); });
            return h('li', 'cp-task', h('span', '', task), b);
          });
          const all = h('button', 'cp-btn', t('w.copilot.allTasks'));
          all.addEventListener('click', () => { haptic(); rows.forEach((r) => { const b = r.querySelector('button'); if (!b.disabled) addTask(b, r.firstChild.textContent); }); });
          parts.push(h('div', 'cp-h', t('w.copilot.tasks')), h('ul', 'cp-ul', ...rows), all);
        }
        out.replaceChildren(...(parts.length ? parts : [h('div', 'empty', t('w.copilot.nothing'))]));
      } catch (e) {
        out.replaceChildren(h('div', 'empty', e.message || t('panel.pcNoAnswer')));
      } finally { sum.disabled = false; }
    });
    return { destroy() { alive = false; stop(); } };
  },
};
