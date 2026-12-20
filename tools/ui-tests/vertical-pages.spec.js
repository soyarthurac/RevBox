// Page direction (Settings › Page switching): vertical stacks the pages one above the other, a swipe up turns to the
// next page and a swipe down to the previous one, and the keys, the dots and /api/goto land on the same pages.
// Also the Shortcut grid's "One row that slides sideways": the keys beyond the columns wait to the right of the row.
const { test, expect } = require('@playwright/test');

test.use({ hasTouch: true });

const note = (id) => ({ id: 'n-' + id, type: 'note', x: 0, y: 0, w: 12, h: 6, options: { text: id } });
const IDS = ['one', 'two', 'three'];

async function open(page, display = {}, extra = {}) {
  await page.goto('/panel/style.css');
  await page.evaluate(({ display, extra }) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify({
      night: { enabled: false }, rules: [], shortcuts: [],
      pages: ['one', 'two', 'three'].map((id) => ({ id, title: id, widgets: [{ id: 'n-' + id, type: 'note', x: 0, y: 0, w: 12, h: 6, options: { text: id } }] })),
      ...extra, display: { idleReturnSec: 0, ...display },
    }));
  }, { display, extra });
  await page.goto('/panel/');
}

const shown = (page) => page.evaluate(() => {
  const r = document.getElementById('pager').getBoundingClientRect();
  return document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2)?.closest('.page')?.dataset.id;
});
const activeDot = (page) => page.locator('#dots i').evaluateAll((d) => d.findIndex((x) => x.classList.contains('on')));

async function swipeUp(page, dir) {
  const cdp = await page.context().newCDPSession(page);
  const vp = page.viewportSize();
  const x = Math.round(vp.width / 2), from = vp.height * (dir < 0 ? 0.8 : 0.2), to = from + dir * vp.height * 0.6;
  const at = (y) => [{ x, y: Math.round(y), id: 1 }];
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: at(from) });
  for (let i = 1; i <= 8; i++) {
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: at(from + (to - from) * i / 8) });
    await page.waitForTimeout(16);
  }
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await cdp.detach();
}

test('vertical: the pages stack, a swipe up turns to the next page and the keys move up and down', async ({ page }) => {
  await open(page, { pageDirection: 'vertical' });
  await expect(page.locator('body')).toHaveClass(/pager-vertical/);
  const tops = await page.locator('#pager > .page').evaluateAll((ps) => ps.map((p) => Math.round(p.getBoundingClientRect().top)));
  expect(tops[1]).toBeGreaterThan(tops[0]);
  await expect.poll(() => shown(page)).toBe('one');
  await swipeUp(page, -1);
  await expect.poll(() => shown(page)).toBe('two');
  await expect.poll(() => activeDot(page)).toBe(1);
  await page.evaluate(() => window.onAndroidKey('next'));
  await expect.poll(() => shown(page)).toBe('three');
  await page.evaluate(() => window.onAndroidKey('prev'));
  await expect.poll(() => shown(page)).toBe('two');
  await swipeUp(page, 1);
  await expect.poll(() => shown(page)).toBe('one');
  expect(await page.evaluate(() => document.getElementById('pager').scrollLeft)).toBe(0);
});

test('horizontal stays the default', async ({ page }) => {
  await open(page);
  await expect(page.locator('body')).not.toHaveClass(/pager-vertical/);
  const lefts = await page.locator('#pager > .page').evaluateAll((ps) => ps.map((p) => Math.round(p.getBoundingClientRect().left)));
  expect(lefts[1]).toBeGreaterThan(lefts[0]);
});

test('a one-row Shortcut grid that slides keeps "columns" keys in view and scrolls to the rest', async ({ page }) => {
  const shortcuts = Array.from({ length: 10 }, (_, i) => ({ id: 's' + i, label: 'Key ' + i }));
  await open(page, {}, { shortcuts, pages: [{ id: 'one', title: 'one', widgets: [{ id: 'g', type: 'shortcuts', x: 0, y: 0, w: 12, h: 1, options: { columns: 4, scroll: true } }] }] });
  const grid = page.locator('.deck-grid.deck-scroll');
  await expect(grid.locator('.key')).toHaveCount(10);
  const fit = await grid.evaluate((g) => {
    const r = g.getBoundingClientRect();
    return [...g.querySelectorAll('.key')].filter((k) => { const b = k.getBoundingClientRect(); return b.left >= r.left - 1 && b.right <= r.right + 1; }).length;
  });
  expect(fit).toBe(4);
  expect(await grid.evaluate((g) => g.scrollWidth > g.clientWidth)).toBe(true);
  // without the option the keys wrap into rows as before
  await open(page, {}, { shortcuts, pages: [{ id: 'one', title: 'one', widgets: [{ id: 'g', type: 'shortcuts', x: 0, y: 0, w: 12, h: 3, options: { columns: 4 } }] }] });
  await expect(page.locator('.deck-grid.deck-scroll')).toHaveCount(0);
});

test('"Endless loop" on a sliding Shortcut grid: past the last key comes the first, and back', async ({ page }) => {
  const shortcuts = Array.from({ length: 6 }, (_, i) => ({ id: 's' + i, label: 'Key ' + i }));
  await open(page, {}, { shortcuts, pages: [{ id: 'one', title: 'one', widgets: [{ id: 'g', type: 'shortcuts', x: 0, y: 0, w: 12, h: 1, options: { columns: 4, scroll: true, loop: true } }] }] });
  const grid = page.locator('.deck-grid.deck-scroll.deck-loop');
  // copies for several screen widths on each side (6 keys, 4 columns: 4 copies each way and the middle one), so a
  // hard fling glides on instead of stopping at the end of the row
  await expect(grid.locator('.key')).toHaveCount(54);
  // the first key in view: the row starts on Key 0
  const first = () => grid.evaluate((g) => {
    const r = g.getBoundingClientRect();
    return [...g.querySelectorAll('.key')].find((k) => k.getBoundingClientRect().left >= r.left - 1)?.dataset.id;
  });
  await expect.poll(first).toBe('s0');
  const step = await grid.evaluate((g) => g.children[1].offsetLeft - g.children[0].offsetLeft);
  // four keys on from Key 4 is Key 2 again (6 keys): the row wraps
  await grid.evaluate((g, s) => { g.scrollLeft += s * 8; }, step);
  await expect.poll(first).toBe('s2');
  // and backwards from Key 0 comes Key 5
  await grid.evaluate((g, s) => { g.scrollLeft -= s * 3; }, step);
  await expect.poll(first).toBe('s5');
  // the row is always back on the middle copy, so there is room to go on either way
  await expect.poll(() => grid.evaluate((g, s) => g.scrollLeft >= s * 21 && g.scrollLeft < s * 27, step)).toBe(true);
  // a long fling (20 keys at once) is not stopped by the end of the row, and lands on Key 1 (5 + 20 = 25 = 4 × 6 + 1)
  await grid.evaluate((g, s) => { g.scrollLeft += s * 20; }, step);
  await expect.poll(first).toBe('s1');
  await expect.poll(() => grid.evaluate((g, s) => g.scrollLeft >= s * 21 && g.scrollLeft < s * 27, step)).toBe(true);
  // the jump back to the middle copy leaves snapping on afterwards
  await expect.poll(() => grid.evaluate((g) => g.style.scrollSnapType)).toBe('');
});

test('the first and last keys of a sliding row are drawn whole', async ({ page }) => {
  const shortcuts = Array.from({ length: 10 }, (_, i) => ({ id: 's' + i, label: 'Key ' + i }));
  await open(page, {}, { shortcuts, pages: [{ id: 'one', title: 'one', widgets: [{ id: 'g', type: 'shortcuts', x: 0, y: 0, w: 12, h: 1, options: { columns: 4, scroll: true } }] }] });
  const grid = page.locator('.deck-grid.deck-scroll');
  await expect(grid.locator('.key')).toHaveCount(10);
  const inside = await grid.evaluate((g) => {
    const r = g.getBoundingClientRect(), k = [...g.querySelectorAll('.key')];
    const a = k[0].getBoundingClientRect(), b = k[3].getBoundingClientRect();
    return a.left > r.left && b.right < r.right;
  });
  expect(inside).toBe(true);
});

test('a list with more to show scrolls up and down only, so a quick slanted flick does not turn the page', async ({ page }) => {
  await open(page, {}, { pages: [{ id: 'one', title: 'one', widgets: [{ id: 'n', type: 'note', x: 0, y: 0, w: 12, h: 6, options: { text: 'x' } }] }, { id: 'two', title: 'two', widgets: [] }] });
  const ta = await page.evaluate(async () => {
    const make = (rows) => {
      const list = document.createElement('div');
      list.className = 'ow-list';
      list.style.height = '120px';
      for (let i = 0; i < rows; i++) { const r = document.createElement('div'); r.className = 'ow-row'; r.textContent = 'Row ' + i; list.append(r); }
      document.querySelector('#pager .page').append(list);
      return list;
    };
    const long = make(30), short = make(1);
    await new Promise((r) => setTimeout(r, 600));
    return [getComputedStyle(long).touchAction, getComputedStyle(short).touchAction];
  });
  expect(ta[0]).toBe('pan-y');
  expect(ta[1]).not.toBe('pan-y');
});
