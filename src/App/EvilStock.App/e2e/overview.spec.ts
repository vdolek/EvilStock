import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

/** Opens the editable selection: on a phone the sheet, on a desktop the portfolio picker unless `tags`. */
async function openSelection(page: Page, isMobile: boolean, tags = false) {
  const filter = page.getByRole('region', { name: 'Výběr a období' });
  if (isMobile) await filter.getByRole('button', { name: /Výběr:/ }).click();
  else if (!tags) await filter.getByRole('button', { name: /portfolií?$/ }).click();
}

test('the overview shows an uploaded portfolio, its chart and a selection of nothing', async ({ page, isMobile }) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  await uploadNewAccount(page, `E2E ${id}`, portfolio);
  await expect(page.getByRole('region', { name: 'Výsledek nahrání' })).toBeVisible();

  await page.goto('/?mode=portfolios');
  const row = page.getByRole('table', { name: 'Portfolia' }).getByRole('row', { name: new RegExp(portfolio) });
  await expect(row).toContainText('10 000 Kč');
  await expect(
    page
      .getByRole('img', { name: /Graf hodnoty/ })
      .locator('canvas')
      .first(),
  ).toBeVisible();

  await openSelection(page, isMobile);
  await page.getByRole('button', { name: 'Zrušit výběr' }).click();
  await page.getByRole('button', { name: 'Použít' }).click();
  await expect(page.getByText('Vyberte alespoň jedno portfolio.')).toBeVisible();

  await expect(page).toHaveURL(/portfolios=/);
  await page.reload();
  await expect(page.getByText('Vyberte alespoň jedno portfolio.')).toBeVisible();
});

test('a tag made in Settings groups its portfolio on the overview', async ({ page, isMobile }) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  const tag = `Štítek ${id}`;
  await uploadNewAccount(page, `E2E ${id}`, portfolio);
  await expect(page.getByRole('region', { name: 'Výsledek nahrání' })).toBeVisible();

  await page.goto('/settings/tags');
  await page.getByRole('textbox', { name: /Nový štítek/ }).fill(tag);
  await page.getByRole('button', { name: 'Přidat štítek' }).click();
  await page.getByRole('button', { name: `Portfolia štítku ${tag}` }).click();
  const portfolios = page.getByRole('group', { name: `Portfolia se štítkem ${tag}` });
  await portfolios.getByRole('checkbox', { name: portfolio }).check();
  await portfolios.getByRole('button', { name: 'Uložit' }).click();
  await expect(page.getByText(`1 portfolio: ${portfolio}`)).toBeVisible();

  await page.goto('/');
  const row = page.getByRole('table', { name: 'Štítky' }).getByRole('row', { name: new RegExp(tag) });
  await expect(row).toContainText('10 000 Kč');

  await openSelection(page, isMobile, true);
  await page.getByRole('button', { name: 'Vše', pressed: true }).click();
  if (isMobile) await page.getByRole('button', { name: 'Použít' }).click();
  await expect(page.getByText('Vyberte alespoň jeden štítek.')).toBeVisible();
});

test('a drag across the chart zooms into its days and Zpět goes back', async ({ page, isMobile }) => {
  test.skip(isMobile, 'A touch does not choose a range.');
  const id = crypto.randomUUID().slice(0, 8);
  await uploadNewAccount(page, `E2E ${id}`, `Portfolio ${id}`);
  await expect(page.getByRole('region', { name: 'Výsledek nahrání' })).toBeVisible();

  await page.goto('/?mode=portfolios');
  const chart = page.getByRole('img', { name: /Graf hodnoty/ });
  await expect(chart.locator('canvas').first()).toBeVisible();
  const box = await chart.boundingBox();
  if (!box) throw new Error('The chart has no box.');
  await page.mouse.move(box.x + box.width * 0.3, box.y + box.height / 2);
  await page.mouse.down();
  await page.mouse.move(box.x + box.width * 0.7, box.y + box.height / 2, { steps: 5 });
  await page.mouse.up();

  await expect(page).toHaveURL(/period=custom&from=\d{4}-\d{2}-\d{2}/);
  await page.getByRole('button', { name: 'Zpět' }).click();
  await expect(page).toHaveURL(/\/\?mode=portfolios$/);
});
