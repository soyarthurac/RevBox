// The My day widget (meetings, unread mail, To Do tasks and the Teams status from /api/myday and /api/mstodo) and the
// Files widget (send buttons and the recent transfers from /api/files). The demo makes up the agent's answers.
const { test, expect } = require('@playwright/test');

const config = (type, options = {}, w = 12, h = 6) => ({
  night: { enabled: false }, rules: [], shortcuts: [], display: { language: 'en' }, msTodo: { enabled: true, clientId: null },
  pages: [{ id: 'one', title: 'One', widgets: [{ id: type, type, x: 0, y: 0, w, h, options }] }],
});

async function open(page, cfg) {
  await page.goto('/panel/');
  await page.evaluate((c) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify(c));
  }, cfg);
  await page.reload();
}

async function recordPosts(page, part) {
  await page.evaluate((p) => {
    const real = window.fetch;
    window.__posts = [];
    window.fetch = (url, init) => {
      if (String(url).includes(p) && init?.method === 'POST') window.__posts.push(new URL(String(url), location.href).search);
      return real(url, init);
    };
  }, part);
}

test('My day greets by name and shows the next meeting, the unread mail and the tasks', async ({ page }) => {
  await open(page, config('myday', { name: 'Arthur' }));
  await expect(page.locator('.w-myday .md-hello')).toContainText('Arthur');
  await expect(page.locator('.w-myday .md-meet .md-mtitle')).toHaveText('Design review');
  await expect(page.locator('.w-myday .md-later .md-ltitle').first()).toHaveText('Lunch with Ana');
  await expect(page.locator('.w-myday .md-mrow b')).toHaveText(['Laura Méndez', 'GitHub', 'Carlos Ruiz', 'Sofía Torres']);
  await expect(page.locator('.w-myday .md-tasks .md-tname').first()).toHaveText('Send the invoice');
});

test('My day can hide its parts and keep only the Focused mail', async ({ page }) => {
  await open(page, config('myday', { tasks: false, meetings: false, focused: true }));
  await expect(page.locator('.w-myday .md-mrow b')).toHaveText(['Laura Méndez', 'Carlos Ruiz', 'Sofía Torres']);
  await expect(page.locator('.w-myday .md-meet')).toHaveCount(0);
  await expect(page.locator('.w-myday .md-tasks')).toHaveCount(0);
});

test('Join and a mail row ask the computer, and the status menu sets the Teams status', async ({ page }) => {
  await open(page, config('myday'));
  await expect(page.locator('.w-myday .md-join')).toBeVisible();
  await recordPosts(page, '/myday/action');
  await page.locator('.w-myday .md-join').click();
  await page.locator('.w-myday .md-mrow').first().click();
  await page.locator('.w-myday .md-pres').click();
  await expect(page.locator('.w-myday .md-menu .md-mitem')).toHaveCount(6);
  await page.locator('.w-myday .md-menu .md-mitem').nth(1).click();
  await expect.poll(() => page.evaluate(() => window.__posts)).toEqual([
    `?do=join&link=${encodeURIComponent('https://teams.microsoft.com/l/meetup-join/demo2')}`,
    `?do=mail&id=${'a'.repeat(16)}`,
    '?do=status&status=Busy',
  ]);
});

test('Files shows the send buttons and the recent transfers both ways', async ({ page }) => {
  await open(page, config('files', {}, 8, 4));
  await expect(page.locator('.w-files .fl-send button')).toHaveCount(6);
  await expect(page.locator('.w-files .fl-row .fl-name')).toHaveText([/^IMG_20261219_101500\.jpg.*PC$/, /^Invoice December\.pdf.*Phone$/, /^github\.com.*PC$/]);
  await expect(page.locator('.w-files .fl-row').first()).toHaveClass(/fl-done/);
});

test('Files can hide the send buttons', async ({ page }) => {
  await open(page, config('files', { send: false }, 8, 4));
  await expect(page.locator('.w-files .fl-row')).toHaveCount(3);
  await expect(page.locator('.w-files .fl-send')).toHaveCount(0);
});
