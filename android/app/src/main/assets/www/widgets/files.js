import { API, BROWSER, LOCALE, PANEL_HEADERS, api, bridge, h, t, toast } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';

// ---------------------------------------------------------------- Files: phone ↔ computer, over the cable or the Wi-Fi
// The agent (FileTransfer.cs) lists what was sent either way at /api/files: names, sizes, directions and states, never a
// folder or a path. Sending from the phone is done by the app (a WebView keeps a request's body to itself): it opens the
// camera, the gallery or the file picker, then sends the file to the computer in pieces and tells this page how far it is
// (window.onFilesProgress). The phone's copied text goes to the computer's clipboard through the app's postClipboard, a
// copied web link opens in the computer's browser. Files the computer offers (Explorer's Send to › RevBox, the tray) are
// fetched and saved by the app into Downloads/RevBox (window.onFilesSaved), then the agent is told the phone has them.
// The browser panel sends from the browser itself and downloads offered files with an ordinary link.

const CHUNK = 4 * 1024 * 1024;
const live = new Map(); // id → { id, name, size, done, state, error } for the files this phone is sending now
const fetching = new Set(); // offered files the app is saving now (or has asked for), one request each
const saved = new Set(); // offered files saved on this phone, which the app can open
const listeners = new Set();
const changed = () => listeners.forEach((f) => f());

/** "1.2 MB", "640 KB", "12 B" in the panel's language. */
export function sizeText(bytes) {
  const n = Number(bytes) || 0;
  const units = ['B', 'KB', 'MB', 'GB'];
  let i = 0, v = n;
  while (v >= 1024 && i < units.length - 1) { v /= 1024; i++; }
  return `${v.toLocaleString(LOCALE, { maximumFractionDigits: v < 10 && i > 0 ? 1 : 0 })} ${units[i]}`;
}

/** An emoji for a file by its extension (the row's icon), and the colour behind it. */
export function kindOf(name, state) {
  if (state === 'text') return ['📋', 'fl-amber'];
  if (state === 'link') return ['🔗', 'fl-blue'];
  const ext = String(name || '').split('.').pop().toLowerCase();
  if (/^(jpe?g|png|gif|webp|heic|heif|bmp|svg|avif)$/.test(ext)) return ['🖼️', 'fl-blue'];
  if (/^(mp4|mov|mkv|webm|avi|3gp)$/.test(ext)) return ['🎬', 'fl-violet'];
  if (/^(mp3|m4a|wav|ogg|opus|flac|aac)$/.test(ext)) return ['🎵', 'fl-violet'];
  if (/^(xlsx?|csv|ods|numbers)$/.test(ext)) return ['📊', 'fl-green'];
  if (/^(docx?|odt|rtf|txt|md|pages)$/.test(ext)) return ['📝', 'fl-blue'];
  if (ext === 'pdf') return ['📄', 'fl-red'];
  if (/^(zip|rar|7z|tar|gz)$/.test(ext)) return ['🗜️', 'fl-amber'];
  if (/^(apk|exe|msi)$/.test(ext)) return ['📦', 'fl-amber'];
  return ['📄', 'fl-grey'];
}

/** "now", "5 min ago", "yesterday" or a date: how long ago something was sent. */
export function agoText(at, now = Date.now()) {
  const min = Math.floor((now - at) / 60_000);
  if (min < 1) return t('w.files.justNow');
  if (min < 60) return t('w.files.minAgo', { n: min });
  const d = new Date(at), today = new Date(now);
  if (d.toDateString() === today.toDateString()) return d.toLocaleTimeString(LOCALE, { hour: 'numeric', minute: '2-digit' });
  const yesterday = new Date(now - 86_400_000);
  if (d.toDateString() === yesterday.toDateString()) return t('w.files.yesterday');
  return d.toLocaleDateString(LOCALE, { day: 'numeric', month: 'short' });
}

/** The list to show: the files sent now (from the app) first, then the agent's, newest first, each once. */
export function merged(items, sending, count) {
  const out = [];
  const seen = new Set();
  for (const s of sending) { seen.add(s.id); out.push({ ...s, dir: 'in', at: s.at || Date.now() }); }
  for (const i of Array.isArray(items) ? items : []) {
    if (seen.has(i.id)) continue;
    seen.add(i.id);
    out.push(i);
  }
  return out.slice(0, Math.max(1, count));
}

// The app's reports: how far a file being sent is, and an offered file saved on the phone (or not).
window.onFilesProgress = (json) => {
  let p;
  try { p = typeof json === 'string' ? JSON.parse(json) : json; } catch (_) { return; }
  if (!p || !p.id) return;
  live.set(p.id, { ...(live.get(p.id) || { at: Date.now() }), ...p });
  if (p.state === 'done') {
    toast(t('w.files.sent', { name: p.name || '' }), 'ok');
    setTimeout(() => { live.delete(p.id); changed(); }, 4000);
  } else if (p.state === 'error') {
    toast(p.error || t('w.files.failed'), 'err');
    setTimeout(() => { live.delete(p.id); changed(); }, 6000);
  }
  changed();
};
window.onFilesSaved = (json) => {
  let p;
  try { p = typeof json === 'string' ? JSON.parse(json) : json; } catch (_) { return; }
  if (!p || !p.id) return;
  fetching.delete(p.id);
  if (p.ok) {
    saved.add(p.id);
    toast(t('w.files.received', { name: p.name || '' }), 'ok');
    fetch(`${API}/files/got?id=${encodeURIComponent(p.id)}`, { method: 'POST', cache: 'no-store', headers: PANEL_HEADERS }).catch(() => {});
  } else toast(p.error || t('w.files.saveFailed'), 'err');
  changed();
};
try { for (const id of JSON.parse(bridge?.filesSaved?.() || '[]')) saved.add(id); } catch (_) { /* none yet */ }

/** The browser panel sends a file itself, piece by piece, as the app does. */
async function sendFromBrowser(file) {
  const id = (crypto.randomUUID ? crypto.randomUUID() : String(Math.random()).slice(2) + Date.now()).replace(/-/g, '').padEnd(32, '0').slice(0, 32);
  const report = (extra) => window.onFilesProgress({ id, name: file.name, size: file.size, ...extra });
  let done = 0;
  report({ done, state: 'part' });
  try {
    do {
      const piece = file.slice(done, Math.min(file.size, done + CHUNK));
      const q = `id=${id}&name=${encodeURIComponent(file.name)}&offset=${done}&total=${file.size}`;
      const r = await fetch(`${API}/files/upload?${q}`, { method: 'POST', cache: 'no-store', headers: PANEL_HEADERS, body: piece });
      const j = await r.json().catch(() => ({}));
      if (r.status === 409 && typeof j.done === 'number') { done = j.done; continue; }
      if (!r.ok) throw new Error(j.error || t('w.files.failed'));
      done = j.done;
      report({ done, state: j.complete ? 'done' : 'part', name: j.name || file.name });
      if (j.complete) return;
    } while (done < file.size || file.size === 0);
  } catch (e) { report({ state: 'error', error: e.message }); }
}

W.files = {
  needs: ['tick'],
  create(box, { o }) {
    const count = Math.max(1, Math.min(20, Number(o.count) || 6));
    const showSend = o.send !== false;
    let data = null, failed = false, lastKey = '';
    const title = h('div', 'w-title', o.title || t('w.files.title'), h('span', 'w-sub', ''));
    const body = h('div', 'fl-body');
    box.append(title, body);
    box.classList.add('fl-widget');
    const load = () => api('/files', 'GET', 6000).then((r) => { data = r; failed = false; fetchOffered(); }, () => { failed = true; return false; });

    // an offered file is fetched as soon as the panel sees it (the app saves it into Downloads/RevBox)
    const fetchOffered = () => {
      if (!bridge?.filesDownload) return;
      for (const i of data?.items || []) {
        if (i.dir !== 'out' || i.state !== 'ready' || fetching.has(i.id) || saved.has(i.id)) continue;
        if (bridge.filesDownload(i.id, i.name, i.size) === true) fetching.add(i.id);
      }
    };

    // the browser panel: a hidden file input of its own (the app opens its own pickers)
    const input = h('input');
    input.type = 'file';
    input.multiple = true;
    input.hidden = true;
    input.onchange = () => { for (const f of input.files || []) sendFromBrowser(f); input.value = ''; };
    box.append(input);

    const pick = (kind) => {
      if (bridge?.filesPick) { if (bridge.filesPick(kind) !== true) toast(t('w.files.failed'), 'err'); return; }
      if (BROWSER) {
        input.accept = kind === 'photo' || kind === 'gallery' ? 'image/*,video/*' : '';
        if (kind === 'photo') input.setAttribute('capture', 'environment'); else input.removeAttribute('capture');
        input.click();
        return;
      }
      toast(t('w.files.phoneOnly'));
    };

    const post = async (path, okText) => {
      try {
        const r = await fetch(`${API}${path}`, { method: 'POST', cache: 'no-store', headers: PANEL_HEADERS });
        const j = await r.json().catch(() => ({}));
        if (!r.ok) toast(j.error || t('w.files.failed'), 'err'); else if (okText) toast(okText, 'ok');
      } catch (_) { toast(t('panel.pcNoAnswer'), 'err'); }
      setTimeout(async () => { await load(); lastKey = ''; render(); }, 600);
    };

    const clipText = () => { try { return bridge?.clipboardText ? String(bridge.clipboardText() || '') : ''; } catch (_) { return ''; } };
    const sendClipboard = async () => {
      let text = clipText();
      if (!text && !bridge && navigator.clipboard?.readText) { try { text = await navigator.clipboard.readText(); } catch (_) { /* refused */ } }
      if (!text) { toast(t('w.files.noText')); return; }
      if (bridge?.postClipboard) {
        const id = 1 + Math.floor(Math.random() * 2_000_000_000);
        const prev = window.onClipboardPosted;
        window.onClipboardPosted = (rid, status, raw) => {
          if (rid !== id) { if (prev) prev(rid, status, raw); return; }
          window.onClipboardPosted = prev;
          let j = {};
          try { j = JSON.parse(raw || '{}'); } catch (_) { /* not JSON */ }
          if (status >= 200 && status < 300) toast(t('w.files.textSent'), 'ok'); else toast(j.error || t('w.files.failed'), 'err');
          setTimeout(async () => { await load(); lastKey = ''; render(); }, 400);
        };
        if (bridge.postClipboard(id, '/api/files/text?from=files', text) !== true) { window.onClipboardPosted = prev; toast(t('w.files.failed'), 'err'); }
        return;
      }
      try {
        const r = await fetch(`${API}/files/text`, { method: 'POST', cache: 'no-store', headers: { ...PANEL_HEADERS, 'Content-Type': 'application/json' }, body: JSON.stringify({ text }) });
        const j = await r.json().catch(() => ({}));
        toast(r.ok ? t('w.files.textSent') : j.error || t('w.files.failed'), r.ok ? 'ok' : 'err');
      } catch (_) { toast(t('panel.pcNoAnswer'), 'err'); }
    };
    const openLink = async () => {
      let text = clipText().trim();
      if (!text && !bridge && navigator.clipboard?.readText) { try { text = (await navigator.clipboard.readText()).trim(); } catch (_) { /* refused */ } }
      const url = (text.match(/https?:\/\/\S+/i) || [])[0];
      if (!url) { toast(t('w.files.noLink')); return; }
      post(`/files/link?url=${encodeURIComponent(url)}`, t('w.files.linkOpened'));
    };

    const btn = (cls, glyph, label, onclick) => {
      const b = h('button', `fl-btn ${cls}`, h('span', 'fl-glyph', glyph), h('span', 'fl-label', label));
      b.type = 'button';
      b.setAttribute('aria-label', label);
      b.onclick = onclick;
      return b;
    };

    const sendArea = () => {
      const drop = h('button', 'fl-drop',
        h('span', 'fl-arrow', '⤒'),
        h('span', 'fl-dtext', t('w.files.drop')),
        h('span', 'fl-dsub', t('w.files.lands', { pc: data?.computer || t('w.files.computer') })));
      drop.type = 'button';
      drop.onclick = () => pick('any');
      return h('div', 'fl-send',
        h('div', 'fl-head', t('w.files.toPc')),
        drop,
        h('div', 'fl-acts',
          btn('fl-pri', '📷', t('w.files.photo'), () => pick('photo')),
          btn('', '🖼️', t('w.files.gallery'), () => pick('gallery')),
          btn('', '📄', t('w.files.file'), () => pick('file'))),
        h('div', 'fl-acts fl-two',
          btn('', '📋', t('w.files.clipboard'), sendClipboard),
          btn('', '🔗', t('w.files.link'), openLink)));
    };

    const row = (i) => {
      const [glyph, tint] = kindOf(i.name, i.state);
      const toPc = i.dir === 'in';
      const badge = h('span', `fl-dir ${toPc ? 'fl-up' : 'fl-down'}`, toPc ? t('w.files.arrowPc') : t('w.files.arrowPhone'));
      const meta = [];
      let bar = '';
      if (i.state === 'part') {
        const pct = i.size ? Math.min(100, Math.round((i.done / i.size) * 100)) : 0;
        bar = h('div', 'fl-bar', h('i'));
        bar.firstChild.style.width = pct + '%';
        meta.push(t('w.files.progress', { done: sizeText(i.done), size: sizeText(i.size) }));
      } else if (i.state === 'error') meta.push(i.error || t('w.files.failed'));
      else {
        meta.push(agoText(i.at));
        if (i.state === 'text') meta.push(t('w.files.onClipboard'));
        else if (i.state === 'link') meta.push(t('w.files.openedPc'));
        else if (i.size) meta.push(sizeText(i.size));
        if (i.state === 'ready') meta.push(fetching.has(i.id) ? t('w.files.saving') : t('w.files.waiting'));
      }
      let action = '';
      if (!toPc && (saved.has(i.id) || i.state === 'sent') && bridge?.filesOpen) {
        action = h('button', 'fl-act', t('w.files.open'));
        action.type = 'button';
        action.onclick = () => { if (bridge.filesOpen(i.id) !== true) toast(t('w.files.openFailed'), 'err'); };
      } else if (!toPc && i.state === 'ready' && !bridge) {
        action = h('a', 'fl-act', t('w.files.download'));
        action.href = `${API}/files/get?id=${encodeURIComponent(i.id)}`;
        action.download = i.name;
        action.onclick = () => setTimeout(() => post(`/files/got?id=${encodeURIComponent(i.id)}`), 1500);
      } else if (toPc && i.state === 'done') {
        action = h('button', 'fl-act', t('w.files.showPc'));
        action.type = 'button';
        action.onclick = () => post(`/files/reveal?id=${encodeURIComponent(i.id)}`);
      }
      return h('div', `fl-row fl-${i.state}`,
        h('span', `fl-ic ${tint}`, glyph),
        h('span', 'fl-txt',
          h('span', 'fl-name', h('span', 'fl-n', i.name), badge),
          bar,
          h('span', 'fl-meta', meta.join(' · '))),
        action);
    };

    const render = () => {
      const sending = [...live.values()];
      const key = JSON.stringify([data, failed, sending, [...fetching], [...saved], Math.floor(Date.now() / 60_000)]);
      if (key === lastKey) return;
      lastKey = key;
      title.querySelector('.w-sub').textContent = '';
      const items = merged(data?.items, sending, count);
      const recent = h('div', 'fl-recent',
        h('div', 'fl-head', t('w.files.recent')),
        items.length ? h('div', 'fl-list', ...items.map(row))
          : h('div', 'empty', failed ? t('w.unavailable') : data ? t('w.files.none') : t('w.loading')));
      body.replaceChildren(...(showSend ? [sendArea(), recent] : [recent]));
    };

    const redraw = () => { lastKey = ''; render(); };
    listeners.add(redraw);
    const tick = every(5_000, async () => { const ok = await load(); render(); return ok; }, 5_000);
    return { update: () => { tick(); render(); }, destroy: () => listeners.delete(redraw) };
  },
};
