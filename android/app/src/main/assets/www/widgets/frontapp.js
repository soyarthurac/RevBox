import { API, PANEL_HEADERS, api, h, t } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';

// ---------------------------------------------------------------- App in front: the focused app's CPU, memory and I/O
// The agent reads the window in front (Windows) and adds up every process of that app from its process list: CPU
// (share of the whole computer), memory (working set) and input / output per second (files and network together:
// Windows keeps no per-app network figure a normal program can read). A small chart keeps the last minute of CPU.

const ICONS = new Map();
function iconUrl(name) {
  if (!ICONS.has(name)) {
    ICONS.set(name, fetch(`${API}/procs/icon?name=${encodeURIComponent(name)}`, { headers: PANEL_HEADERS })
      .then((r) => (r.ok ? r.blob() : null)).then((b) => (b ? URL.createObjectURL(b) : null)).catch(() => null));
  }
  return ICONS.get(name);
}

const fmtMem = (mb) => (mb >= 1024 ? (mb / 1024).toFixed(1) + ' GB' : Math.round(mb) + ' MB');
const fmtIo = (kb) => (kb == null ? '–' : kb >= 1024 ? (kb / 1024).toFixed(1) + ' MB/s' : Math.round(kb) + ' KB/s');

W.frontapp = {
  needs: ['tick'],
  create(box, { o }) {
    const history = [];
    let app = '';
    const icon = h('span', 'fa-icon');
    const name = h('b', 'fa-name', '…');
    const sub = h('small', 'fa-sub', '');
    const cell = (label) => { const v = h('b', null, '–'); return [h('div', 'fa-cell', h('small', null, label), v), v]; };
    const [cpuCell, cpuV] = cell(t('w.frontapp.cpu'));
    const [memCell, memV] = cell(t('w.frontapp.mem'));
    const [ioCell, ioV] = cell(t('w.frontapp.io'));
    const chart = h('div', 'fa-chart');
    box.append(h('div', 'fa-head', icon, h('div', 'fa-names', name, sub)), h('div', 'fa-cells', cpuCell, memCell, ...(o.io === false ? [] : [ioCell])),
      ...(o.chart === false ? [] : [chart]));

    const setIcon = (proc) => {
      icon.replaceChildren(h('span', 'fa-letter', (proc || '?').slice(0, 1).toUpperCase()));
      iconUrl(proc).then((url) => {
        if (!url || app !== proc) return;
        const img = h('img');
        img.alt = '';
        img.src = url;
        icon.replaceChildren(img);
      });
    };

    const load = async () => {
      let d;
      try { d = await api('/procs/front', 'GET', 4000); } catch (_) { name.textContent = t('panel.pcNoAnswer'); return; }
      if (!d.supported) { name.textContent = t('w.frontapp.windowsOnly'); sub.textContent = ''; return; }
      if (!d.name) { name.textContent = t('w.frontapp.none'); sub.textContent = ''; return; }
      if (d.name !== app) { app = d.name; history.length = 0; setIcon(d.name); }
      name.textContent = d.title || d.name;
      sub.textContent = d.count > 1 ? t('w.frontapp.processes', { n: d.count }) : d.name;
      cpuV.textContent = d.cpu.toFixed(d.cpu < 10 ? 1 : 0) + ' %';
      memV.textContent = fmtMem(d.memMb);
      ioV.textContent = fmtIo(d.ioKbps);
      history.push(d.cpu);
      if (history.length > 30) history.shift();
      const top = Math.max(10, ...history);
      chart.replaceChildren(...history.map((v) => { const bar = h('i'); bar.style.height = Math.max(2, (v / top) * 100) + '%'; return bar; }));
    };
    const tick = every(2000, load);
    return { update: tick };
  },
};
