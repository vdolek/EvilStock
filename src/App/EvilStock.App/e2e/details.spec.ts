import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

test('a portfolio row opens its detail, its asset opens the asset detail and the way back keeps the selection', async ({
  page,
  isMobile,
}) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  const shown = `E2E ${id}`;
  await uploadNewAccount(page, shown, portfolio);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();

  await page.goto('/?mode=portfolios&period=months12');
  await page.getByRole('table', { name: 'Portfolia' }).getByRole('link', { name: shown }).click();
  await expect(page).toHaveURL(/\/portfolios\/[0-9a-f-]+\?mode=portfolios&period=months12$/);
  await expect(page.getByRole('heading', { level: 1, name: shown })).toBeVisible();
  await expect(page.getByRole('table', { name: 'Transakce portfolia' })).toContainText('Nákup');

  await page.getByRole('table', { name: 'Aktiva portfolia' }).getByRole('link', { name: /XYZ/ }).click();
  await expect(page).toHaveURL(/\/assets\/[^?]+\?mode=portfolios&period=months12$/);
  await expect(page.getByRole('table', { name: /^Portfolia s / })).toContainText(shown);

  if (isMobile) {
    await page.getByRole('link', { name: 'Zpět na portfolio' }).click();
    await expect(page).toHaveURL(/\/portfolios\/[0-9a-f-]+\?(?=.*mode=portfolios)(?=.*period=months12)/);
    await page.getByRole('link', { name: 'Zpět na Přehled' }).click();
  } else
    await page.getByRole('navigation', { name: 'Drobečková navigace' }).getByRole('link', { name: 'Přehled' }).click();
  await expect(page).toHaveURL(/\/\?(?=.*mode=portfolios)(?=.*period=months12)/);
});
