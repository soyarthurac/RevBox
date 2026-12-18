// RevBox's Home template (templates.json): Clock and Now playing side by side, four metric tiles under them and a row of
// eight app shortcuts along the bottom.
const { test, expect } = require('@playwright/test');

async function openHome(page) {
  await page.goto('/panel/style.css');
  await page.evaluate(() => localStorage.clear()); // no saved layout: the demo builds its pages from templates.json
  await page.goto('/panel/');
  // the settings (and the template they are built from) load apart from the push; wait for them, and for the page to draw
  await expect.poll(async () => page.evaluate(async () => (await import('/panel/main.js')).cfgVersion)).not.toBeNull();
  await expect(page.locator('#pager > .page[data-id="home"] .w-clock')).toBeVisible();
  // no poll and no late answer may put the demo's own data back while the spec sets its own
  await page.evaluate(async () => { window.onAppPause(true); await (await import('/panel/main.js')).loadWork(); });
}

const HOME = '#pager > .page[data-id="home"]';
const homeWidgets = (page) => page.evaluate(async () => (await import('/panel/main.js')).cfg.pages.find((p) => p.id === 'home').widgets);
const area = (page, cls) => page.locator(`${HOME} ${cls}`).first().evaluate((el) => el.style.gridArea.replace(/\s/g, ''));

test('a Home page made from the template has the clock, the player, four tiles and a row of shortcuts', async ({ page }) => {
  await openHome(page);
  const ws = await homeWidgets(page);
  expect(ws.map((w) => w.type)).toEqual(['clock', 'media', 'stat', 'stat', 'stat', 'stat', 'shortcuts']);
  expect(ws.filter((w) => w.type === 'stat').map((w) => w.options.metric)).toEqual(['cpu', 'gpu', 'ram', 'net']);
  expect(ws.find((w) => w.type === 'shortcuts').options.columns).toBe(8);
});

test('the clock and the player share the top half, the tiles and the shortcuts fill the rows under them', async ({ page }) => {
  await openHome(page);
  expect(await area(page, '.w-clock')).toBe('1/1/span3/span6');
  expect(await area(page, '.w-media')).toBe('1/7/span3/span6');
  await expect(page.locator(`${HOME} .w-stat`)).toHaveCount(4);
  expect(await area(page, '.w-shortcuts')).toBe('6/1/span1/span12');
});
