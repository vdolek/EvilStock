import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

/** Picks a split by the select where the split buttons do not fit, else by its button. */
async function split(page: Page, value: string, label: string): Promise<void> {
  const select = page.getByRole('combobox', { name: 'Rozdělit podle' });
  const button = page.getByRole('button', { name: label, exact: true });
  await expect(select.or(button).first()).toBeVisible();
  if (await select.isVisible()) await select.selectOption(value);
  else await button.click();
}

test('the allocation keeps the selection and period of the address and a part opens its detail', async ({
  page,
  isMobile,
}) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  const shown = `E2E ${id}`;
  await uploadNewAccount(page, shown, portfolio);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();

  await page.goto('/?mode=portfolios&period=year');
  if (isMobile) await page.getByRole('button', { name: /^Výběr:/ }).click();
  await page.getByRole('searchbox', { name: 'Hledat portfolio nebo účet' }).fill(portfolio);
  await page.getByRole('checkbox', { name: shown }).check();
  if (isMobile) await page.getByRole('button', { name: 'Použít' }).click();
  await expect(page).toHaveURL(/portfolios=/);
  const selected = new URL(page.url()).searchParams.get('portfolios') ?? '';

  if (isMobile) await page.getByRole('link', { name: 'Analýzy' }).click();
  await page.getByRole('link', { name: /^Alokace/ }).click();
  await expect(page).toHaveURL(/\/allocation\?/);
  await expect(page.getByRole('region', { name: 'Rozložení', exact: true })).toBeVisible();

  await split(page, 'portfolio', 'Portfolio');
  await expect(page).toHaveURL(/by=portfolio/);
  await page.getByRole('list', { name: 'Díly' }).getByRole('link').first().click();

  await expect(page).toHaveURL(/\/portfolios\//);
  const address = new URL(page.url()).searchParams;
  expect(address.get('portfolios')).toBe(selected);
  expect(address.get('period')).toBe('year');
});

test('a currency of the allocation opens the assets of Přehled filtered by it', async ({ page }) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  await uploadNewAccount(page, `E2E ${id}`, portfolio);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();

  await page.goto('/allocation?period=year');
  await split(page, 'currency', 'Měna');
  await expect(page).toHaveURL(/by=currency/);
  await expect(page.getByRole('region', { name: 'Vliv kurzu' })).toBeVisible();
  await page.getByRole('list', { name: 'Díly' }).getByRole('link').first().click();

  await expect(page).toHaveURL(/table=assets/);
  expect(new URL(page.url()).searchParams.get('currencies')).toBeTruthy();
  await expect(page.getByRole('table', { name: 'Aktiva' })).toBeVisible();
});
