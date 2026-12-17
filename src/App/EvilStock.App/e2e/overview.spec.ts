import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

/** On a phone the selection opens in a sheet; on a desktop it lies in the page. */
async function openSelection(page: Page, isMobile: boolean) {
  if (isMobile) await page.getByRole('button', { name: /^Výběr:/ }).click();
}

/** On a phone the sheet applies its draft on confirming; on a desktop a change applies at once. */
async function applySelection(page: Page, isMobile: boolean) {
  if (isMobile) await page.getByRole('button', { name: 'Použít' }).click();
}

test('the overview shows an uploaded portfolio, its chart and a selection narrowed to it', async ({
  page,
  isMobile,
}) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  const shown = `E2E ${id}`;
  await uploadNewAccount(page, shown, portfolio);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();

  await page.goto('/?mode=portfolios');
  const table = page.getByRole('table', { name: 'Portfolia' });
  await expect(table.getByRole('row', { name: new RegExp(shown) })).toContainText('10 000 Kč');
  await expect(
    page
      .getByRole('img', { name: /Graf hodnoty/ })
      .locator('canvas')
      .first(),
  ).toBeVisible();

  await openSelection(page, isMobile);
  await page.getByRole('searchbox', { name: 'Hledat portfolio nebo účet' }).fill(portfolio);
  await page.getByRole('checkbox', { name: shown }).check();
  await applySelection(page, isMobile);
  await expect(page).toHaveURL(/portfolios=/);
  const narrowed = page.getByText(/^1 z \d+ portfoli[aí] · Portu$/).first();
  await expect(narrowed).toBeVisible();

  await page.reload();
  await expect(narrowed).toBeVisible();
  await expect(table.getByRole('row', { name: new RegExp(shown) })).toBeVisible();
  await openSelection(page, isMobile);
  await page.getByRole('button', { name: 'Zrušit filtr' }).click();
  await applySelection(page, isMobile);
  await expect(page).not.toHaveURL(/portfolios=/);
});

test('a tag made in Settings groups its portfolio on the overview', async ({ page, isMobile }) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  const shown = `E2E ${id}`;
  const tag = `Štítek ${id}`;
  await uploadNewAccount(page, shown, portfolio);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();

  await page.goto('/settings/tags');
  await page.getByRole('button', { name: 'Nový štítek' }).click();
  const dialog = page.getByRole('dialog', { name: 'Nový štítek' });
  await dialog.getByRole('textbox', { name: /Název/ }).fill(tag);
  await dialog.getByRole('searchbox', { name: 'Hledat portfolio' }).fill(portfolio);
  await dialog.getByRole('checkbox', { name: shown }).check();
  await dialog.getByRole('button', { name: 'Uložit' }).click();
  await expect(page.getByRole('row', { name: new RegExp(tag) })).toContainText(shown);

  await page.goto('/');
  const table = page.getByRole('table', { name: 'Štítky' });
  await expect(table.getByRole('row', { name: new RegExp(tag) })).toContainText('10 000 Kč');

  await openSelection(page, isMobile);
  await page.getByRole('searchbox', { name: 'Hledat štítek' }).fill(tag);
  await page.getByRole('checkbox', { name: tag }).check();
  await applySelection(page, isMobile);
  await expect(page).toHaveURL(/tags=/);
  await expect(page.getByText(/^1 z \d+ štítk[uů] · 1 portfolio$/).first()).toBeVisible();
});

test('a drag across the chart zooms into its days, Escape cancels it and Zpět goes back', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'A touch does not choose a range.');
  const id = crypto.randomUUID().slice(0, 8);
  await uploadNewAccount(page, `E2E ${id}`, `Portfolio ${id}`);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();

  await page.goto('/?mode=portfolios');
  const chart = page.getByRole('img', { name: /Graf hodnoty/ });
  await expect(chart.locator('canvas').first()).toBeVisible();
  const box = await chart.boundingBox();
  if (!box) throw new Error('The chart has no box.');
  const drag = async (escape: boolean) => {
    await page.mouse.move(box.x + box.width * 0.3, box.y + box.height / 2);
    await page.mouse.down();
    await page.mouse.move(box.x + box.width * 0.7, box.y + box.height / 2, { steps: 5 });
    if (escape) await page.keyboard.press('Escape');
    await page.mouse.up();
  };

  await drag(true);
  await expect(page.locator('app-line-chart .chart-range'), 'Escape drops the dragged range').toHaveCount(0);
  await expect(page).toHaveURL(/\/\?mode=portfolios$/);

  await drag(false);
  await expect(page).toHaveURL(/period=custom&from=\d{4}-\d{2}-\d{2}/);
  await page.getByRole('button', { name: 'Zpět na celé období' }).click();
  await expect(page).toHaveURL(/\/\?mode=portfolios$/);
});
