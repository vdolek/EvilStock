import { readFile } from 'node:fs/promises';
import { expect, test } from './fixtures';

test('the Taxes page downloads both PDFs of the year shown', async ({ page }) => {
  await page.goto('/taxes');
  await expect(page.getByRole('heading', { level: 1, name: 'Daně' })).toBeVisible();

  for (const [label, suffix] of [
    ['Plný přehled', '-plny.pdf'],
    ['Pro úřad', '-pro-urad.pdf'],
  ] as const) {
    const download = page.waitForEvent('download');
    await page.getByRole('button', { name: 'Exportovat' }).filter({ visible: true }).click();
    await page
      .getByRole('dialog', { name: 'Exportovat' })
      .getByRole('button', { name: `Stáhnout ${label}` })
      .click();
    const file = await download;
    expect(file.suggestedFilename()).toMatch(new RegExp(`^dane-\\d{4}${suffix.replace('.', '\\.')}$`));
    const path = await file.path();
    expect((await readFile(path)).subarray(0, 5).toString()).toBe('%PDF-');
  }
});
