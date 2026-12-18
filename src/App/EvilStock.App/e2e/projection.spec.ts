import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

test('the projection keeps the selection and the overview period of the address and draws its chart', async ({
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
  await page.getByRole('link', { name: /^Projekce/ }).click();
  await expect(page).toHaveURL(/\/projection\?/);
  await expect(page.getByRole('heading', { level: 1, name: 'Projekce' })).toBeAttached();
  await expect(page.getByText(/^1 z \d+ portfoli[aí] · Portu/).first()).toBeVisible();
  await expect(
    page
      .getByRole('img', { name: /Graf projekce/ })
      .locator('canvas')
      .first(),
  ).toBeVisible();

  await page.getByRole('link', { name: 'Přehled' }).click();
  await expect(page).toHaveURL(/\/\?/);
  const address = new URL(page.url()).searchParams;
  expect(address.get('portfolios')).toBe(selected);
  expect(address.get('period')).toBe('year');
});
