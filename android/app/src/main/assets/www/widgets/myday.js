import { API, LOCALE, PANEL_HEADERS, api, h, t, toast, tpv } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';
import { presenceClass, presenceKey } from './teams.js';
import { listedNames, shownLists } from './mstodo.js';

// ---------------------------------------------------------------- My day: the day's Microsoft 365 at one look
// The agent answers /api/myday (MyDay.cs): the day's next timed events from every calendar (Outlook's with their Join
// links), the newest unread Outlook mail (sender and subject only) and the Teams status, and whether this widget may
// change it (Settings › General › Microsoft To Do). The tasks come from /api/mstodo, as for the To Do widget. A tap joins
// a meeting or opens a message on the computer, ticks or adds a task, or changes the Teams status.

/** "morning", "afternoon" or "evening" for an hour of the phone's clock. */
export function partOfDay(hour) {
  return hour >= 5 && hour < 12 ? 'morning' : hour >= 12 && hour < 19 ? 'afternoon' : 'evening';
}

/** Up to two letters for a sender's name ("Laura Méndez" → "LM"). */
export function initials(name) {
  const words = String(name || '').replace(/[\s.,;:()"'<>@_\-]+/g, ' ').trim().split(' ').filter(Boolean);
  if (!words.length) return '?';
  const first = (w) => Array.from(w)[0] || '';
  return (words.length === 1 ? Array.from(words[0]).slice(0, 2).join('') : first(words[0]) + first(words[words.length - 1])).toUpperCase();
}

/** A steady colour for a name (the avatar behind the initials). */
export function tintOf(name) {
  let n = 0;
  for (const ch of String(name || '')) n = (n * 31 + ch.codePointAt(0)) >>> 0;
  return ['#2979ff', '#ab47bc', '#26a69a', '#ef6c00', '#5c6bc0', '#ec407a', '#00acc1', '#7cb342'][n % 8];
}

/** The meeting's line above its title: "Now", "Next meeting · in 25 min" or "Next meeting · 4:30 PM". */
export function whenText(e, now = Date.now()) {
  if (e.start <= now) return t('w.myday.now');
  const min = Math.round((e.start - now) / 60_000);
  if (min <= 90) return t('w.myday.nextIn', { n: Math.max(1, min) });
  return t('w.myday.nextAt', { time: timeText(e.start, now) });
}

function timeText(ms, now = Date.now()) {
  const d = new Date(ms);
  const sameDay = new Date(now).toDateString() === d.toDateString();
  const time = d.toLocaleTimeString(LOCALE, { hour: 'numeric', minute: '2-digit' });
  return sameDay ? time : `${t('w.myday.tomorrow')} ${time}`;
}

const STATUSES = [['Available', 'w.teams.available'], ['Busy', 'w.teams.busy'], ['DoNotDisturb', 'w.teams.dnd'],
  ['BeRightBack', 'w.teams.brb'], ['Away', 'w.teams.away'], ['reset', 'w.myday.statusReset']];

W.myday = {
  needs: ['tick'],
  create(box, { o }) {
    const count = Math.max(1, Math.min(8, Number(o.count) || 4));
    const show = { meetings: o.meetings !== false, mail: o.mail !== false, tasks: o.tasks !== false, presence: o.presence !== false };
    const listed = listedNames(o.list);
    let day = null, todo = null, failed = false, lastKey = '', menu = false, adding = false, draft = '';
    const pending = new Set();
    const body = h('div', 'md-body');
    box.append(body);
    box.classList.add('md-widget');

    const loadDay = () => api('/myday', 'GET', 6000).then((r) => { day = r; failed = false; }, () => { failed = true; return false; });
    const loadTodo = () => (show.tasks ? api('/mstodo', 'GET', 8000).then((r) => { todo = r; }, () => false) : Promise.resolve());

    const act = async (q, okText) => {
      const ctl = new AbortController();
      const timer = setTimeout(() => ctl.abort(), 15000);
      try {
        const r = await fetch(`${API}/myday/action?${q}`, { method: 'POST', cache: 'no-store', headers: PANEL_HEADERS, signal: ctl.signal });
        const j = await r.json().catch(() => ({}));
        if (!r.ok) { toast(j.error || t('w.myday.failed'), 'err'); return false; }
        if (okText) toast(okText, 'ok');
        return true;
      } catch (_) { toast(t('panel.pcNoAnswer'), 'err'); return false; } finally { clearTimeout(timer); }
    };
    const refresh = (ms = 1500) => setTimeout(async () => { await Promise.all([loadDay(), loadTodo()]); lastKey = ''; render(); }, ms);

    // the To Do list this widget shows: the one named in its options, else the default "Tasks" list
    const theList = () => {
      const lists = todo?.snapshot?.lists || [];
      return (listed.length ? shownLists(lists, listed)[0] : null) || lists.find((l) => l.kind === 'defaultList') || lists[0] || null;
    };

    const toggle = async (list, task) => {
      if (pending.has(task.id)) return;
      pending.add(task.id);
      const done = !task.done;
      task.done = done;
      lastKey = ''; render();
      try {
        const r = await fetch(`${API}/mstodo/toggle?list=${encodeURIComponent(list.id)}&task=${encodeURIComponent(task.id)}&done=${done}`,
          { method: 'POST', cache: 'no-store', headers: PANEL_HEADERS });
        const j = await r.json().catch(() => ({}));
        if (!r.ok) { task.done = !done; toast(j.error || t('w.mstodo.failed'), 'err'); }
      } catch (_) { task.done = !done; toast(t('panel.pcNoAnswer'), 'err'); }
      finally { pending.delete(task.id); lastKey = ''; render(); }
    };

    const addTask = async (list, title) => {
      const text = title.trim();
      if (!text) { adding = false; lastKey = ''; render(); return; }
      adding = false; draft = '';
      if (await act(`do=task&list=${encodeURIComponent(list.id)}&title=${encodeURIComponent(text)}`, t('w.myday.taskAdded'))) refresh(800);
      lastKey = ''; render();
    };

    const greeting = () => {
      const name = String(o.name || '').trim();
      const word = t('w.myday.' + partOfDay(new Date().getHours()));
      return name ? t('w.myday.greetName', { greeting: word, name }) : word;
    };

    const summary = (events, mail, tasks) => {
      const parts = [new Date().toLocaleDateString(LOCALE, { weekday: 'long', day: 'numeric', month: 'long' })];
      if (show.meetings) parts.push(t('w.myday.meetingsCount', { n: events.filter((e) => new Date(e.start).toDateString() === new Date().toDateString()).length }));
      if (show.mail && mail?.state === 'ok') parts.push(t('w.myday.unreadCount', { n: mail.unread }));
      if (show.tasks && tasks) parts.push(t('w.myday.tasksCount', { n: tasks.filter((x) => !x.done).length }));
      return parts.join(' · ');
    };

    const presencePill = () => {
      const p = day?.presence;
      const key = presenceKey(p);
      const pill = h('button', 'md-pres',
        h('span', `tm-dot ${p ? presenceClass(p.availability) : 'tm-grey'}`),
        h('span', null, key ? t(key) : day?.presenceState === 'off' ? t('w.teams.presenceOff') : day?.presenceState === 'ok' ? '…' : t('w.teams.signIn')),
        day?.canSetPresence ? h('span', 'md-caret', '▾') : '');
      pill.type = 'button';
      pill.onclick = () => {
        if (!day?.canSetPresence) { toast(t('w.myday.statusHint')); return; }
        menu = !menu; lastKey = ''; render();
      };
      const wrap = h('div', 'md-pwrap', pill);
      if (menu) {
        wrap.append(h('div', 'md-menu', ...STATUSES.map(([value, label]) => {
          const b = h('button', 'md-mitem', value === 'reset' ? '' : h('span', `tm-dot ${presenceClass(value)}`), t(label));
          b.type = 'button';
          b.onclick = async () => { menu = false; lastKey = ''; render(); if (await act(`do=status&status=${value}`)) refresh(2500); };
          return b;
        })));
      }
      return wrap;
    };

    const meetingsCard = (events) => {
      const card = h('div', 'md-card md-meet');
      if (!events.length) {
        card.append(h('div', 'md-lab md-blue', t('w.myday.meetings')), h('div', 'md-empty', t('w.myday.noMeetings')));
        return card;
      }
      const [next, ...later] = events;
      const head = h('div', 'md-lab md-blue', whenText(next));
      const place = [`${timeText(next.start)} – ${new Date(next.end).toLocaleTimeString(LOCALE, { hour: 'numeric', minute: '2-digit' })}`];
      if (next.location) place.push(next.location);
      card.append(head, h('div', 'md-mtitle', next.title), h('div', 'md-sub', place.join(' · ')));
      if (next.join) {
        const join = h('button', 'md-join', '🎥 ', t('w.calendar.join'));
        join.type = 'button';
        join.onclick = () => act(`do=join&link=${encodeURIComponent(next.join)}`, t('w.calendar.joining'));
        card.append(h('div', 'md-jrow', join));
      }
      // "I'm running late": a short mail to the organizer, in this panel's language (only for someone else's meeting,
      // with Mail.Send allowed in Settings); a long press picks 10 or 15 minutes instead of 5
      if (next.lateTo && next.start - Date.now() < 2 * 3600_000) {
        const late = h('button', 'md-late', '🏃 ', t('w.myday.late'));
        late.type = 'button';
        late.title = tpv('Tell {name}', { name: next.lateTo });
        const send = (min) => {
          if (!confirm(tpv('Send {name}: "I\'m running about {n} minutes late"?', { name: next.lateTo, n: min }))) return;
          const text = tpv('I\'m running about {n} minutes late. Sorry!', { n: min });
          act(`do=late&start=${next.start}&title=${encodeURIComponent(next.title)}&text=${encodeURIComponent(text)}`, tpv('Sent to {name}', { name: next.lateTo }));
        };
        late.onclick = () => send(5);
        late.oncontextmenu = (ev) => { ev.preventDefault(); const n = Number(prompt(t('w.myday.lateMinutes'), '10')); if (n > 0 && n <= 120) send(Math.round(n)); };
        let row = card.querySelector('.md-jrow');
        if (!row) { row = h('div', 'md-jrow'); card.append(row); }
        row.append(late);
      }
      for (const e of later.slice(0, count - 1)) {
        const line = h('div', 'md-later', h('span', 'md-ltime', timeText(e.start)), h('span', 'md-ltitle', e.title));
        if (e.join) {
          const j = h('button', 'md-ljoin', t('w.calendar.join'));
          j.type = 'button';
          j.onclick = () => act(`do=join&link=${encodeURIComponent(e.join)}`, t('w.calendar.joining'));
          line.append(j);
        }
        card.append(line);
      }
      return card;
    };

    const mailCard = (mail) => {
      const card = h('div', 'md-card md-mail');
      const unread = mail?.state === 'ok' ? mail.unread : null;
      card.append(h('div', 'md-lrow', h('span', 'md-lab md-amber', t('w.myday.mail')), unread != null ? h('span', 'md-count', t('w.myday.unreadCount', { n: unread })) : ''));
      if (!mail || mail.state === 'loading') { card.append(h('div', 'md-empty', t('w.loading'))); return card; }
      if (mail.state === 'off') { card.append(h('div', 'md-empty', t('w.myday.outlookOff'))); return card; }
      if (mail.state !== 'ok') { card.append(h('div', 'md-empty', t(mail.state === 'signIn' ? 'w.teams.signIn' : 'w.unavailable'))); return card; }
      const items = (mail.items || []).filter((m) => o.focused !== true || m.focused).slice(0, count);
      if (!items.length) { card.append(h('div', 'md-empty', t('w.myday.inboxZero'))); return card; }
      for (const m of items) {
        const av = h('span', 'md-av', initials(m.from));
        av.style.background = tintOf(m.from) + '55';
        const row = h('button', 'md-mrow', av, h('span', 'md-mtext', h('b', null, m.from), h('span', 'md-subj', m.subject || '—')));
        row.type = 'button';
        row.onclick = () => act(`do=mail&id=${encodeURIComponent(m.id)}`, t('w.myday.mailOpened'));
        card.append(row);
      }
      return card;
    };

    const tasksCard = () => {
      const card = h('div', 'md-card md-tasks');
      const list = theList();
      const plus = h('button', 'md-add', t('w.myday.add'));
      plus.type = 'button';
      plus.onclick = () => { if (!list) return; adding = true; lastKey = ''; render(); };
      card.append(h('div', 'md-lrow', h('span', 'md-lab md-green', list ? t('w.myday.tasksOf', { list: list.name }) : t('w.myday.tasks')), list ? plus : ''));
      if (!todo) { card.append(h('div', 'md-empty', t('w.loading'))); return card; }
      if (!todo.enabled || !todo.signedIn) { card.append(h('div', 'md-empty', t('w.myday.todoOff'))); return card; }
      if (!list) { card.append(h('div', 'md-empty', t('w.myday.noTasks'))); return card; }
      if (adding) {
        const field = h('input', 'md-input');
        field.type = 'text';
        field.maxLength = 200;
        field.placeholder = t('w.myday.newTask');
        field.value = draft;
        field.oninput = () => { draft = field.value; };
        field.onkeydown = (ev) => { if (ev.key === 'Enter') addTask(list, field.value); else if (ev.key === 'Escape') { adding = false; lastKey = ''; render(); } };
        const ok = h('button', 'md-ok', '✓');
        ok.type = 'button';
        ok.setAttribute('aria-label', t('w.myday.add'));
        ok.onclick = () => addTask(list, field.value);
        card.append(h('div', 'md-newrow', field, ok));
        setTimeout(() => field.focus(), 0);
      }
      const tasks = list.tasks || [];
      if (!tasks.length && !adding) card.append(h('div', 'md-empty', t('w.myday.allDone')));
      for (const task of tasks.slice(0, adding ? Math.max(1, count - 1) : count)) {
        const row = h('button', `md-trow${task.done ? ' done' : ''}`, h('span', 'md-box', task.done ? '✓' : ''),
          h('span', 'md-ttext', h('span', 'md-tname', task.title),
            task.due && !task.done ? h('span', 'md-due', task.due <= new Date().toISOString().slice(0, 10) ? t('w.myday.dueToday') : task.due) : ''));
        row.type = 'button';
        row.onclick = () => toggle(list, task);
        card.append(row);
      }
      return card;
    };

    const render = () => {
      if (adding && body.contains(document.activeElement) && document.activeElement?.tagName === 'INPUT') return; // keep typing
      const key = JSON.stringify([day, todo, failed, menu, adding, Math.floor(Date.now() / 30_000)]);
      if (key === lastKey) return;
      lastKey = key;
      if (failed && !day) { body.replaceChildren(h('div', 'empty', t('w.unavailable'))); return; }
      if (!day) { body.replaceChildren(h('div', 'empty', t('w.loading'))); return; }
      const events = Array.isArray(day.events) ? day.events : [];
      const tasks = theList()?.tasks;
      const head = h('div', 'md-head',
        h('div', 'md-hello', h('div', 'md-greet', greeting()), h('div', 'md-sum', summary(events, day.mail, tasks))),
        show.presence ? presencePill() : '');
      const cards = [];
      if (show.meetings) cards.push(meetingsCard(events));
      if (show.mail) cards.push(mailCard(day.mail));
      if (show.tasks) cards.push(tasksCard());
      const grid = h('div', 'md-grid', ...cards);
      grid.style.setProperty('--md-cols', String(Math.max(1, cards.length)));
      body.replaceChildren(head, grid);
    };

    const tick = every(30_000, async () => { const [a] = await Promise.all([loadDay(), loadTodo()]); render(); return a; }, 10_000);
    return { update: () => { tick(); render(); } };
  },
};
