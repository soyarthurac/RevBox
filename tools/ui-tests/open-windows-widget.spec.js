// The Open windows widget: the windows from /api/windows (the demo makes up five), the one in front marked, and, only
// with "Allow switching and closing windows" on, a tap that brings one to the front and buttons that minimize or close it.
const { test, expect } = require('@playwright/test');

const config = (options = {}) => ({
  night: { enabled: false }, rules: [], shortcuts: [], display: { language: 'en' },
  pages: [{ id: 'one', title: 'One', widgets: [{ id: 'ow', type: 'windows', x: 0, y: 0, w: 6, h: 6, options }] }],
});

async function open(page, cfg) {
  await page.goto('/panel/');
  await page.evaluate((c) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify(c));
  }, cfg);
  await page.reload();
}

async function recordActions(page) {
  await page.evaluate(() => {
    const real = window.fetch;
    window.__actions = [];
    window.fetch = (url, init) => {
      if (String(url).includes('/windows/action')) window.__actions.push(new URL(String(url), location.href).searchParams.toString());
      return real(url, init);
    };
  });
}

test('lists the windows front-most first, the one in front marked and a minimized one dimmed', async ({ page }) => {
  await open(page, config());
  await expect(page.locator('.w-windows .ow-name')).toHaveText(['RevBox – Visual Studio Code', 'Inbox - Outlook',
    'Weekly sync | Microsoft Teams', 'Downloads', 'Spotify Premium']);
  await expect(page.locator('.w-windows .ow-row').first()).toHaveClass(/front/);
  await expect(page.locator('.w-windows .ow-row').last()).toHaveClass(/min/);
  await expect(page.locator('.w-windows .w-sub')).toHaveText('5');
  // without the option there are no buttons, and a tap asks nothing of the computer
  await expect(page.locator('.w-windows .ow-btn')).toHaveCount(0);
  await recordActions(page);
  await page.locator('.w-windows .ow-row').nth(1).click();
  await expect(page.locator('.toast')).toContainText('Allow switching');
  expect(await page.evaluate(() => window.__actions)).toEqual([]);
});

test('with control on, a tap focuses the window and the buttons minimize and close it, naming the widget', async ({ page }) => {
  await open(page, config({ control: true }));
  await expect(page.locator('.w-windows .ow-row')).toHaveCount(5);
  await recordActions(page);
  const row = page.locator('.w-windows .ow-row').nth(1);
  await row.click();
  await row.locator('.ow-btn').first().click();
  await row.locator('.ow-btn').last().click();
  await expect.poll(() => page.evaluate(() => window.__actions.length)).toBe(3);
  expect(await page.evaluate(() => window.__actions)).toEqual([
    'id=1002&action=focus&page=one&widget=ow',
    'id=1002&action=minimize&page=one&widget=ow',
    'id=1002&action=close&page=one&widget=ow',
  ]);
});
