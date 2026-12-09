// The Microsoft To Do widget: the lists from /api/mstodo (the demo makes up three: Tasks, Work and Groceries), a tab per
// list or every list one after another, the lists a widget names, and a tap that ticks a task by its list and id.
const { test, expect } = require('@playwright/test');

const config = (options = {}, display = { language: 'en' }) => ({
  night: { enabled: false }, rules: [], shortcuts: [], display, msTodo: { enabled: true, clientId: null },
  pages: [{ id: 'one', title: 'One', widgets: [{ id: 'td', type: 'mstodo', x: 0, y: 0, w: 6, h: 6, options }] }],
});

async function open(page, cfg) {
  await page.goto('/panel/');
  await page.evaluate((c) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify(c));
  }, cfg);
  await page.reload();
}

test('a tab per list, the first list open, its open tasks counted', async ({ page }) => {
  await open(page, config());
  await expect(page.locator('.w-mstodo .td-tab .td-tname')).toHaveText(['Tasks', 'Work', 'Groceries']);
  await expect(page.locator('.w-mstodo .td-row .td-name')).toHaveText(['Send the invoice', 'Call the bank', 'Buy a birthday present']);
  await expect(page.locator('.w-mstodo .td-row').first()).toHaveClass(/td-overdue/);
  await expect(page.locator('.w-mstodo .td-row').nth(1)).toHaveClass(/td-today/);
  await expect(page.locator('.w-mstodo .w-sub')).toHaveText('8');
  await page.locator('.w-mstodo .td-tab', { hasText: 'Groceries' }).click();
  await expect(page.locator('.w-mstodo .td-row .td-name')).toHaveText(['Milk', 'Bread', 'Coffee']);
});

test('the all-lists layout shows every list with its heading, and a widget can name its lists', async ({ page }) => {
  await open(page, config({ layout: 'all' }));
  await expect(page.locator('.w-mstodo .td-hname')).toHaveText(['Tasks', 'Work', 'Groceries']);
  await expect(page.locator('.w-mstodo .td-tabs')).toBeHidden();
  await open(page, config({ layout: 'all', lists: 'work, grocer' }));
  await expect(page.locator('.w-mstodo .td-hname')).toHaveText(['Work', 'Groceries']);
});

test('a tap ticks the task by its list and id, and a second tap unticks it', async ({ page }) => {
  await open(page, config());
  await page.evaluate(() => {
    const real = window.fetch;
    window.__ticks = [];
    window.fetch = (url, init) => {
      if (String(url).includes('/mstodo/toggle')) window.__ticks.push({ query: new URL(String(url), location.href).search, method: init?.method });
      return real(url, init);
    };
  });
  const row = page.locator('.w-mstodo .td-row').nth(1);
  await row.click();
  await expect(page.locator('.w-mstodo .td-row').nth(1)).toHaveClass(/done/);
  await expect(page.locator('.w-mstodo .td-row').nth(1)).toHaveAttribute('aria-pressed', 'true');
  await expect(page.locator('.w-mstodo .w-sub')).toHaveText('7');
  await page.locator('.w-mstodo .td-row').nth(1).click();
  await expect(page.locator('.w-mstodo .td-row').nth(1)).not.toHaveClass(/done/);
  await expect.poll(() => page.evaluate(() => window.__ticks)).toEqual([
    { query: `?list=${'l1'.repeat(8)}&task=${'b'.repeat(16)}&done=true`, method: 'POST' },
    { query: `?list=${'l1'.repeat(8)}&task=${'b'.repeat(16)}&done=false`, method: 'POST' },
  ]);
});

test('a refused tick is put back and says why', async ({ page }) => {
  await open(page, config());
  await page.evaluate(() => {
    const real = window.fetch;
    window.fetch = (url, init) => String(url).includes('/mstodo/toggle')
      ? Promise.resolve(new Response('{"error":"That task is no longer in the list"}', { status: 400 })) : real(url, init);
  });
  await page.locator('.w-mstodo .td-row').first().click();
  await expect(page.locator('#toast')).toContainText('That task is no longer in the list');
  await expect(page.locator('.w-mstodo .td-row').first()).not.toHaveClass(/done/);
});

test('it speaks the panel language', async ({ page }) => {
  await open(page, config({}, { language: 'es' }));
  await expect(page.locator('.w-mstodo .w-title')).toContainText('Tareas');
  await expect(page.locator('.w-mstodo .td-row')).toHaveCount(3);
});
