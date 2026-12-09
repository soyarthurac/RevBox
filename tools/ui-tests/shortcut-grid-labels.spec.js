// The Shortcut grid can hide the keys' names ("Show the label" off): only the icons show, and each key keeps its name for
// screen readers.
const { test, expect } = require('@playwright/test');

const config = (options) => ({
  night: { enabled: false }, rules: [], display: { language: 'en' },
  shortcuts: [{ id: 'one', label: 'One', icon: '⭐' }, { id: 'two', label: 'Two', icon: '🎵' }],
  pages: [{ id: 'p', title: 'P', widgets: [{ id: 'g', type: 'shortcuts', x: 0, y: 0, w: 6, h: 2, options }] }],
});

async function open(page, cfg) {
  await page.goto('/panel/');
  await page.evaluate((c) => { localStorage.clear(); localStorage.setItem('pb-demo-config', JSON.stringify(c)); }, cfg);
  await page.reload();
}

test('the grid shows the names by default', async ({ page }) => {
  await open(page, config({ columns: 2 }));
  await expect(page.locator('.w-shortcuts .key .k-label')).toHaveText(['One', 'Two']);
  await expect(page.locator('.w-shortcuts .key .k-label').first()).toBeVisible();
});

test('with "Show the label" off only the icons show, and the keys keep their names', async ({ page }) => {
  await open(page, config({ columns: 2, showLabel: false }));
  await expect(page.locator('.w-shortcuts .key')).toHaveCount(2);
  await expect(page.locator('.w-shortcuts .key .k-label').first()).toBeHidden();
  await expect(page.locator('.w-shortcuts .key .k-icon').first()).toBeVisible();
  await expect(page.locator('.w-shortcuts .key').first()).toHaveAttribute('aria-label', 'One');
});
