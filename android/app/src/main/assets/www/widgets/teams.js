import { API, LOCALE, PANEL_HEADERS, api, h, t, toast } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';

// ---------------------------------------------------------------- Teams: presence, the call's buttons and the next meetings
// The agent answers /api/teams: the Teams presence (Settings › General › Microsoft 365, "Teams presence"), whether a call is
// on (Teams uses the microphone), whether Teams is open, and the current and next online meetings of the calendars with
// their Join links. The buttons ask the agent to press Teams' own shortcuts (microphone, camera, raise hand, leave) on the
// computer, or to open a meeting there.

/** Presence colour class for an availability (Available, Busy, DoNotDisturb, Away, BeRightBack, Offline…). */
export function presenceClass(availability) {
  switch (availability) {
    case 'Available': case 'AvailableIdle': return 'tm-green';
    case 'Busy': case 'BusyIdle': return 'tm-red';
    case 'DoNotDisturb': return 'tm-dnd';
    case 'Away': case 'BeRightBack': return 'tm-amber';
    default: return 'tm-grey';
  }
}

/** The presence's own words, translated: the activity when it says more (In a call, Presenting), else the availability. */
export function presenceKey(p) {
  if (!p) return null;
  if (p.activity === 'InACall' || p.activity === 'InAConferenceCall' || p.activity === 'InAMeeting') return 'w.teams.inMeeting';
  if (p.activity === 'Presenting') return 'w.teams.presenting';
  return {
    Available: 'w.teams.available', AvailableIdle: 'w.teams.available', Busy: 'w.teams.busy', BusyIdle: 'w.teams.busy',
    DoNotDisturb: 'w.teams.dnd', Away: 'w.teams.away', BeRightBack: 'w.teams.brb', Offline: 'w.teams.offline',
  }[p.availability] || 'w.teams.unknown';
}

/** "in 12 min", "now" or the start time, for a meeting. */
function when(m, now = Date.now()) {
  if (m.now) return t('w.teams.now');
  const min = Math.round((m.start - now) / 60_000);
  if (min <= 60) return t('w.teams.inMin', { n: Math.max(1, min) });
  const d = new Date(m.start);
  const sameDay = new Date(now).toDateString() === d.toDateString();
  return sameDay ? d.toLocaleTimeString(LOCALE, { hour: 'numeric', minute: '2-digit' })
    : d.toLocaleString(LOCALE, { weekday: 'short', hour: 'numeric', minute: '2-digit' });
}

W.teams = {
  needs: ['tick'],
  create(box, { o }) {
    const showMeetings = o.meetings !== false;
    let data = null, failed = false, lastKey = '';
    const busy = new Set();
    const title = h('div', 'w-title', o.title || 'Teams', h('span', 'w-sub', ''));
    const body = h('div', 'tm-body');
    box.append(title, body);
    const load = () => api('/teams', 'GET', 6000).then((r) => { data = r; failed = false; }, () => { failed = true; return false; });

    const act = async (action, link) => {
      if (busy.has(action)) return;
      busy.add(action);
      const ctl = new AbortController();
      const timer = setTimeout(() => ctl.abort(), 10000);
      try {
        const q = `do=${action}${link ? '&link=' + encodeURIComponent(link) : ''}`;
        const r = await fetch(`${API}/teams/action?${q}`, { method: 'POST', cache: 'no-store', headers: PANEL_HEADERS, signal: ctl.signal });
        const j = await r.json().catch(() => ({}));
        if (!r.ok) toast(j.error || t('w.teams.failed'), 'err');
        else if (action === 'join') toast(t('w.calendar.joining'));
      } catch (_) { toast(t('panel.pcNoAnswer'), 'err'); }
      finally {
        clearTimeout(timer);
        busy.delete(action);
        setTimeout(async () => { await load(); lastKey = ''; render(); }, 800);
      }
    };

    const button = (action, glyph, label, extra = '') => {
      const b = h('button', `tm-btn${extra}`, h('span', 'tm-glyph', glyph), h('span', 'tm-label', label));
      b.type = 'button';
      b.setAttribute('aria-label', label);
      b.onclick = () => act(action);
      return b;
    };

    const render = () => {
      const key = JSON.stringify([data, failed, Math.floor(Date.now() / 30_000)]);
      if (key === lastKey) return;
      lastKey = key;
      const sub = title.querySelector('.w-sub');
      if (failed || !data) { sub.textContent = ''; body.replaceChildren(h('div', 'empty', t(failed ? 'w.unavailable' : 'w.loading'))); return; }
      const d = data;
      // presence: a dot and its words, or why there is none
      const pKey = presenceKey(d.presence);
      const presence = h('div', 'tm-presence',
        h('span', `tm-dot ${d.presence ? presenceClass(d.presence.availability) : 'tm-grey'}`),
        h('span', 'tm-ptext', pKey ? t(pKey)
          : d.presenceState === 'off' ? t('w.teams.presenceOff')
          : d.presenceState === 'ok' ? t('w.loading') : t('w.teams.signIn')));
      sub.textContent = d.inCall ? t('w.teams.inCall') : '';
      box.classList.toggle('tm-live', !!d.inCall);
      const parts = [presence];
      if (!d.supported) parts.push(h('div', 'tm-note', t('w.windows.windowsOnly')));
      else if (!d.running) parts.push(h('div', 'tm-note', t('w.teams.notOpen')));
      else {
        parts.push(h('div', 'tm-btns',
          button('mute', '🎙️', t('w.teams.mute')),
          button('camera', '📷', t('w.teams.camera')),
          button('hand', '✋', t('w.teams.hand')),
          button('leave', '📞', t('w.teams.leave'), ' tm-leave')));
      }
      if (showMeetings) {
        const meetings = Array.isArray(d.meetings) ? d.meetings : [];
        if (!meetings.length) parts.push(h('div', 'tm-note', t('w.teams.noMeetings')));
        for (const m of meetings) {
          const join = h('button', 'tm-join', t('w.calendar.join'));
          join.type = 'button';
          join.onclick = () => act('join', m.join);
          parts.push(h('div', `tm-meeting${m.now ? ' now' : ''}`,
            h('span', 'tm-mtext', h('span', 'tm-mtitle', m.title), h('span', 'tm-mwhen', when(m))), join));
        }
      }
      body.replaceChildren(...parts);
    };

    const tick = every(15_000, async () => { const ok = await load(); render(); return ok; }, 10_000);
    return { update: () => { tick(); render(); } };
  },
};
