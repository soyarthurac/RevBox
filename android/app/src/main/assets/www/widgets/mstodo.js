import { API, LOCALE, PANEL_HEADERS, api, h, t, toast } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';

// ---------------------------------------------------------------- To Do: my Microsoft To Do lists and their open tasks
// The agent reads every list (section) and its open tasks from Microsoft To Do (Settings › General › Microsoft To Do,
// docs/MSTODO.md) every two minutes while a widget uses them, so the widget reads /api/mstodo: each list's id, name and
// kind, and each task's id, title, whether it is completed or important, and its due day. A tap on a task asks the agent to
// mark it completed (or not again) by its list and id; the agent changes only a task from the list it gave the phone.

/** The lists a widget shows (its "lists" option), lower case; empty = every list. */
export function listedNames(text) {
  return String(text ?? '').split(',').map((s) => s.trim().toLowerCase()).filter(Boolean);
}

/** The lists a widget shows, in the agent's order (the default list first). */
export function shownLists(lists, listed) {
  return (Array.isArray(lists) ? lists : []).filter((l) => !listed.length || listed.some((n) => String(l.name || '').toLowerCase().includes(n)));
}

/** A due day ("yyyy-MM-dd") on the phone's clock: overdue, today or later. */
export function dueState(day, now = new Date()) {
  if (!day) return null;
  const today = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
  return day < today ? 'overdue' : day === today ? 'today' : 'later';
}

function dueText(day) {
  const [y, m, d] = day.split('-').map(Number);
  return new Date(y, m - 1, d).toLocaleDateString(LOCALE, { day: 'numeric', month: 'short' });
}

W.mstodo = {
  needs: ['tick'],
  create(box, { o }) {
    const listed = listedNames(o.lists);
    const tabs = o.layout !== 'all';
    let data = null, failed = false, lastKey = '', current = null;
    const pending = new Set(); // tasks being changed: one tap at a time each
    const title = h('div', 'w-title', t('w.mstodo.title'), h('span', 'w-sub', ''));
    const bar = h('div', 'td-tabs');
    const body = h('div', 'td-body');
    box.append(title, bar, body);
    const load = () => api('/mstodo', 'GET', 8000).then((r) => { data = r; failed = false; }, () => { failed = true; return false; });

    const toggle = async (list, task) => {
      if (pending.has(task.id)) return;
      pending.add(task.id);
      const done = !task.done;
      task.done = done; // drawn at once; put back if the agent says no
      lastKey = ''; render();
      const ctl = new AbortController();
      const timer = setTimeout(() => ctl.abort(), 15000);
      try {
        const r = await fetch(`${API}/mstodo/toggle?list=${encodeURIComponent(list.id)}&task=${encodeURIComponent(task.id)}&done=${done}`,
          { method: 'POST', cache: 'no-store', headers: PANEL_HEADERS, signal: ctl.signal });
        const j = await r.json().catch(() => ({}));
        if (!r.ok) { task.done = !done; toast(j.error || t('w.mstodo.failed'), 'err'); }
      } catch (_) { task.done = !done; toast(t('panel.pcNoAnswer'), 'err'); }
      finally { clearTimeout(timer); pending.delete(task.id); lastKey = ''; render(); }
    };

    const row = (list, task) => {
      const state = task.done ? null : dueState(task.due);
      const el = h('button', `td-row${task.done ? ' done' : ''}${task.important ? ' important' : ''}${state ? ' td-' + state : ''}`,
        h('span', 'td-box', task.done ? '✓' : ''),
        h('span', 'td-name', task.title),
        task.important && !task.done ? h('span', 'td-star', '★') : '',
        task.due && !task.done ? h('span', 'td-due', dueText(task.due)) : '');
      el.type = 'button';
      el.dataset.task = task.id;
      el.setAttribute('aria-pressed', task.done ? 'true' : 'false');
      el.onclick = () => toggle(list, task);
      return el;
    };

    const section = (list, withHeading) => {
      const open = list.tasks.filter((x) => !x.done).length;
      return h('div', 'td-section',
        withHeading ? h('div', 'td-heading', h('span', 'td-hname', list.name), h('span', 'td-count', open ? String(open) : '')) : '',
        ...(list.tasks.length ? list.tasks.map((x) => row(list, x)) : [h('div', 'td-empty', t('w.mstodo.none'))]));
    };

    const render = () => {
      const key = JSON.stringify([data, failed, current, Math.floor(Date.now() / 60_000)]);
      if (key === lastKey) return;
      lastKey = key;
      const sub = title.querySelector('.w-sub');
      const empty = (text) => { sub.textContent = ''; bar.replaceChildren(); bar.hidden = true; body.replaceChildren(h('div', 'empty', text)); };
      if (failed || !data) { empty(t(failed ? 'w.unavailable' : 'w.loading')); return; }
      if (!data.enabled) { empty(t('w.mstodo.turnOn')); return; }
      if (!data.signedIn) { empty(t('w.mstodo.signIn')); return; }
      const s = data.snapshot || {};
      if (!s.connected && !(s.lists || []).length) { empty(s.error || t('w.loading')); return; }
      box.title = s.connected ? '' : s.error || '';
      const lists = shownLists(s.lists, listed);
      if (!lists.length) { empty(t('w.mstodo.noLists')); return; }
      const open = lists.reduce((n, l) => n + l.tasks.filter((x) => !x.done).length, 0);
      sub.textContent = open ? String(open) : '';
      // keep the scroll position and the focused task: the list is drawn again after every tap and every minute
      const before = body.querySelector('.td-list');
      const top = before?.scrollTop || 0;
      const focused = before?.contains(document.activeElement) ? document.activeElement.dataset.task : null;
      let list;
      if (tabs) {
        if (!lists.some((l) => l.id === current)) current = lists[0].id;
        bar.hidden = lists.length < 2;
        bar.replaceChildren(...lists.map((l) => {
          const n = l.tasks.filter((x) => !x.done).length;
          const b = h('button', `td-tab${l.id === current ? ' on' : ''}`, h('span', 'td-tname', l.name), n ? h('span', 'td-tcount', String(n)) : '');
          b.type = 'button';
          b.setAttribute('aria-pressed', l.id === current ? 'true' : 'false');
          b.onclick = () => { if (current !== l.id) { current = l.id; lastKey = ''; render(); body.querySelector('.td-list')?.scrollTo(0, 0); } };
          return b;
        }));
        list = h('div', 'td-list', section(lists.find((l) => l.id === current), false));
      } else {
        bar.hidden = true;
        bar.replaceChildren();
        list = h('div', 'td-list', ...lists.map((l) => section(l, lists.length > 1)));
      }
      body.replaceChildren(list);
      list.scrollTop = top;
      if (focused) [...list.querySelectorAll('.td-row')].find((r) => r.dataset.task === focused)?.focus({ preventScroll: true });
    };

    const tick = every(60_000, async () => { const ok = await load(); render(); return ok; }, 15_000);
    return { update: () => { tick(); render(); } };
  },
};
