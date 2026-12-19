import { API, PANEL_HEADERS, api, h, t, toast } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';

// ---------------------------------------------------------------- Open windows: the computer's windows, like Alt+Tab
// The agent lists the windows the taskbar shows (Windows), front-most first, only while an Open windows widget is on an
// enabled page: each one's handle as a number, its title, the process and the app's name, whether it is minimized and
// whether it is the one in front. With the widget's "Allow switching and closing windows" option on, a tap brings a
// window to the front and its small buttons minimize, maximize or close it (closing asks the app, like its X button).

// Program icons by process name, fetched once with the panel header (as the Processes widget does: a plain <img> would
// let any page in a widget's frame learn which programs run) and kept as blob URLs for the panel's lifetime.
const ICONS = new Map();
function iconUrl(proc) {
  if (!proc) return Promise.resolve(null);
  if (!ICONS.has(proc)) {
    ICONS.set(proc, fetch(`${API}/procs/icon?name=${encodeURIComponent(proc)}`, { headers: PANEL_HEADERS })
      .then((r) => (r.ok ? r.blob() : null))
      .then((blob) => (blob ? URL.createObjectURL(blob) : null))
      .catch(() => null));
  }
  return ICONS.get(proc);
}

W.windows = {
  needs: ['tick'],
  create(box, { o, w, page }) {
    const control = o.control === true;
    let data = null, failed = false, lastKey = '';
    const busy = new Set();
    const title = h('div', 'w-title', o.title || t('w.windows.title'), h('span', 'w-sub', ''));
    const body = h('div', 'ow-list');
    box.append(title, body);
    const load = () => api('/windows', 'GET', 6000).then((r) => { data = r; failed = false; }, () => { failed = true; return false; });

    const act = async (win, action) => {
      if (!control) { toast(t('w.windows.turnOnControl')); return; }
      const key = `${win.id}:${action}`;
      if (busy.has(key)) return;
      busy.add(key);
      const ctl = new AbortController();
      const timer = setTimeout(() => ctl.abort(), 8000);
      try {
        const r = await fetch(`${API}/windows/action?id=${encodeURIComponent(win.id)}&action=${action}&page=${encodeURIComponent(page?.id || '')}&widget=${encodeURIComponent(w?.id || '')}`,
          { method: 'POST', cache: 'no-store', headers: PANEL_HEADERS, signal: ctl.signal });
        const j = await r.json().catch(() => ({}));
        if (!r.ok) toast(j.error || t('w.windows.failed'), 'err');
      } catch (_) { toast(t('panel.pcNoAnswer'), 'err'); }
      finally {
        clearTimeout(timer);
        busy.delete(key);
        // the list changes after an action: read it again a moment later, once the window has moved or closed
        setTimeout(async () => { await load(); lastKey = ''; render(); }, 400);
      }
    };

    const icon = (proc) => {
      const letter = h('span', 'ow-icon ow-letter', (proc || '?').slice(0, 1).toUpperCase());
      iconUrl(proc).then((url) => {
        if (!url || !letter.isConnected) return;
        const img = h('img', 'ow-icon');
        img.alt = '';
        img.src = url;
        letter.replaceWith(img);
      });
      return letter;
    };

    const small = (label, glyph, fn, cls = '') => {
      const b = h('button', `ow-btn${cls ? ' ' + cls : ''}`, glyph);
      b.type = 'button';
      b.title = label;
      b.setAttribute('aria-label', label);
      b.onclick = (e) => { e.stopPropagation(); fn(); };
      return b;
    };

    const row = (win) => {
      const el = h('div', `ow-row${win.front ? ' front' : ''}${win.minimized ? ' min' : ''}`,
        icon(win.process),
        h('span', 'ow-text', h('span', 'ow-name', win.title || win.app),
          win.minimized || (win.title && win.title !== win.app)
            ? h('span', 'ow-app', win.minimized ? h('span', 'ow-min', t('w.windows.minimized')) : '', win.title && win.title !== win.app ? win.app : '') : ''),
        control ? h('span', 'ow-btns',
          // a minimized window gets Restore in place of Minimize (the same as a tap on its row: it comes back to the front)
          win.minimized ? small(t('w.windows.restore'), '❐', () => act(win, 'focus'), 'ow-restore')
            : small(t('w.windows.minimize'), '–', () => act(win, 'minimize')),
          small(t('w.windows.maximize'), '▢', () => act(win, 'maximize')),
          small(t('w.windows.close'), '✕', () => act(win, 'close'))) : '');
      el.tabIndex = 0;
      el.setAttribute('role', 'button');
      el.dataset.window = String(win.id);
      el.onclick = () => act(win, 'focus');
      el.onkeydown = (e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); act(win, 'focus'); } };
      return el;
    };

    const render = () => {
      const key = JSON.stringify([data, failed]);
      if (key === lastKey) return;
      lastKey = key;
      const sub = title.querySelector('.w-sub');
      const empty = (text) => { sub.textContent = ''; body.replaceChildren(h('div', 'empty', text)); };
      if (failed || !data) { empty(t(failed ? 'w.unavailable' : 'w.loading')); return; }
      if (!data.supported) { empty(t('w.windows.windowsOnly')); return; }
      const list = Array.isArray(data.windows) ? data.windows : [];
      if (!list.length) { empty(t('w.windows.none')); return; }
      sub.textContent = String(list.length);
      const top = body.scrollTop;
      body.replaceChildren(...list.map(row));
      body.scrollTop = top;
    };

    const tick = every(3000, async () => { const ok = await load(); render(); return ok; }, 10_000);
    return { update: () => { tick(); render(); } };
  },
};
