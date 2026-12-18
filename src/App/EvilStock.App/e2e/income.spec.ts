import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

test('the income keeps the selection and period of the address and draws its chart by months and years', async ({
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
  await page.getByRole('link', { name: /^Příjmy/ }).click();
  await expect(page).toHaveURL(/\/income\?/);
  const address = new URL(page.url()).searchParams;
  expect(address.get('portfolios')).toBe(selected);
  expect(address.get('period')).toBe('year');
  await expect(page.getByRole('img', { name: 'Příjmy po měsících' }).locator('canvas').first()).toBeVisible();

  await page.getByRole('button', { name: 'Roky', exact: true }).click();
  await expect(page).toHaveURL(/view=years/);
  await expect(page.getByRole('img', { name: 'Příjmy po letech' }).locator('canvas').first()).toBeVisible();
});
