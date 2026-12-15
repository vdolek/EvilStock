import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

/** Opens the selection; another test's tag can start the overview by tags. */
async function openSelection(page: Page, isMobile: boolean) {
  await expect(page.getByRole('table')).toBeVisible();
  if (isMobile) await page.getByRole('button', { name: /Výběr:/ }).click();
  const selection = page.getByRole(isMobile ? 'dialog' : 'region', { name: /^Výběr/ });
  await expect(selection.getByRole('checkbox', { name: 'Vše' })).toBeVisible();
  return selection;
}

test('the overview shows an uploaded portfolio, its chart and a selection of nothing', async ({ page, isMobile }) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  await uploadNewAccount(page, `E2E ${id}`, portfolio);
  await expect(page.getByRole('region', { name: 'Výsledek nahrání' })).toBeVisible();

  await page.goto('/');
  let selection = await openSelection(page, isMobile);
  const byPortfolios = selection.getByRole('button', { name: 'Portfolia', exact: true });
  if (await byPortfolios.isVisible()) await byPortfolios.click();
  if (isMobile) await selection.getByRole('button', { name: 'Použít' }).click();

  const row = page.getByRole('table', { name: 'Portfolia' }).getByRole('row', { name: new RegExp(portfolio) });
  await expect(row).toContainText('10 000 Kč');
  await expect(
    page
      .getByRole('img', { name: /Graf hodnoty/ })
      .locator('canvas')
      .first(),
  ).toBeVisible();

  selection = await openSelection(page, isMobile);
  await selection.getByRole('checkbox', { name: 'Vše' }).uncheck();
  if (isMobile) await selection.getByRole('button', { name: 'Použít' }).click();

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

  const selection = await openSelection(page, isMobile);
  await selection.getByRole('checkbox', { name: 'Vše' }).uncheck();
  if (isMobile) await selection.getByRole('button', { name: 'Použít' }).click();
  await expect(page.getByText('Vyberte alespoň jeden štítek.')).toBeVisible();
});
