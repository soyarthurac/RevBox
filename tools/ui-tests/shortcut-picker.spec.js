// The Shortcut grid's own list of keys in the settings: a grid of small tiles (the default) or a list, a click on a tile
// shows its buttons under it, and the section folds to one row of small icons. View and fold are kept in this browser.
const { test, expect } = require('@playwright/test');

const SHORTCUTS = ['Files', 'Terminal', 'Browser', 'Mute'].map((label, i) => ({ id: 'k' + i, label, icon: '⭐', color: '#0ea5e9', cmd: 'x' }));

async function open(page, ids) {
  await page.setViewportSize({ width: 1300, height: 1400 });
  await page.goto('/panel/style.css');
  await page.evaluate(({ shortcuts, ids }) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify({ display: { language: 'en', theme: 'default', idleReturnSec: 0 }, shortcuts,
      pages: [{ id: 'p1', title: 'One', widgets: [{ id: 'g', type: 'shortcuts', x: 0, y: 0, w: 12, h: 6, options: { ids } }] }] }));
  }, { shortcuts: SHORTCUTS, ids });
  await page.goto('/settings/#pages');
  await expect(page.locator('#palette .pal').first()).toBeVisible();
  await page.evaluate(() => { selWidget = 0; renderInspector(); });
  await expect(page.locator('.sc-pick')).toBeVisible();
}

const stored = (page) => page.evaluate(() => cfg.pages[0].widgets[0].options.ids);
const tiles = (page) => page.locator('.sc-pick .sc-tile:not(.sc-add) .kl');

test('the grid shows the chosen shortcuts in order, and a click shows the buttons of that tile only', async ({ page }) => {
  await open(page, ['k0', 'k1', 'k2']);
  await expect(page.locator('.sc-views button.on')).toContainText('Grid');
  await expect(tiles(page)).toHaveText(['Files', 'Terminal', 'Browser']);
  await expect(page.locator('.sc-acts.on')).toHaveCount(0);
  await page.locator('.sc-tile:not(.sc-add)', { hasText: 'Terminal' }).click();
  await expect(page.locator('.sc-acts.on')).toHaveCount(1);
  await page.locator('.sc-acts.on button[aria-label*="Later"]').click();
  expect(await stored(page)).toEqual(['k0', 'k2', 'k1']);
  await expect(tiles(page)).toHaveText(['Files', 'Browser', 'Terminal']);
  await page.locator('.sc-tile:not(.sc-add)', { hasText: 'Terminal' }).click();
  await page.keyboard.press('Escape');
  await expect(page.locator('.sc-acts.on')).toHaveCount(0);
  await page.locator('.sc-tile:not(.sc-add)', { hasText: 'Files' }).click();
  await page.locator('.sc-acts.on button[aria-label="Remove"]').click();
  expect(await stored(page)).toEqual(['k2', 'k1']);
});

test('the add tile lists only the shortcuts not in the list yet and adds another', async ({ page }) => {
  await open(page, ['k0']);
  const sel = page.locator('.sc-addsel');
  await expect(sel.locator('option[value="k0"]')).toHaveCount(0);
  await sel.selectOption('k3');
  expect(await stored(page)).toEqual(['k0', 'k3']);
  await expect(page.locator('.sc-addsel option[value="k3"]')).toHaveCount(0);
});

test('the section folds to a row of small icons, and the view and the fold are remembered', async ({ page }) => {
  await open(page, ['k0', 'k1']);
  await page.locator('.sc-fold').click();
  await expect(page.locator('.sc-strip .sc-mini')).toHaveCount(2);
  await expect(page.locator('.sc-grid')).toHaveCount(0);
  await page.evaluate(() => renderInspector());
  await expect(page.locator('.sc-strip')).toBeVisible();
  await page.locator('.sc-strip').click();
  await page.locator('.sc-views button', { hasText: 'List' }).click();
  await expect(page.locator('.sc-row')).toHaveCount(2);
  await page.evaluate(() => renderInspector());
  await expect(page.locator('.sc-row')).toHaveCount(2);
  await expect(page.locator('.sc-row').first().locator('button[aria-label="Customize"]')).toBeVisible();
});
