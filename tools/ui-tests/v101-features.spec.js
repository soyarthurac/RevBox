// RevBox 1.0.1: the App in front widget, pictures in the clipboard history, the meeting mode and Wi-Fi rule presets,
// and the share-by-QR button of a page. The demo makes up the agent's answers.
const { test, expect } = require('@playwright/test');

const config = (type, options = {}, w = 6, h = 4) => ({
  night: { enabled: false }, rules: [], shortcuts: [], display: { language: 'en' },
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

test('App in front shows the focused app with its CPU, memory and reads / writes', async ({ page }) => {
  await open(page, config('frontapp'));
  await expect(page.locator('.w-frontapp .fa-name')).toHaveText('Visual Studio Code');
  await expect(page.locator('.w-frontapp .fa-sub')).toHaveText('9 processes');
  await expect(page.locator('.w-frontapp .fa-cell b')).toHaveText([/ %$/, /GB$/, /KB\/s$/]);
  await expect(page.locator('.w-frontapp .fa-chart i').first()).toBeAttached();
});

test('App in front can leave out the reads / writes and the chart', async ({ page }) => {
  await open(page, config('frontapp', { io: false, chart: false }));
  await expect(page.locator('.w-frontapp .fa-cell')).toHaveCount(2);
  await expect(page.locator('.w-frontapp .fa-chart')).toHaveCount(0);
});

test('a copied picture shows as a thumbnail with its size in the clipboard history', async ({ page }) => {
  await open(page, config('clipboard', { record: true }, 4, 5));
  const pic = page.locator('.w-clipboard .cb-image').first();
  await expect(pic.locator('.cb-size')).toHaveText('1280×720');
  await expect(pic.locator('img.cb-pic')).toHaveAttribute('src', /^blob:/);
  await expect(page.locator('.w-clipboard .cb-row')).toHaveCount(4);
});

test('the meeting mode preset adds its key and two rules that last while a calendar event is on', async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 860 });
  await page.goto('/settings/#rules');
  const before = await page.locator('#ruleList .rule').count();
  await page.locator('#rulePresets button', { hasText: 'Meeting mode' }).click();
  await expect(page.locator('#ruleList .rule')).toHaveCount(before + 2);
  await page.locator('#rulePresets button', { hasText: 'At home (Wi-Fi)' }).click();
  await expect(page.locator('#ruleList .rule')).toHaveCount(before + 3);
  await expect(page.locator('#ruleList .rule').last()).toContainText('Wi-Fi');
});
