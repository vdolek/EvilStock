import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

test('the overview shows an uploaded portfolio, its chart and a selection of nothing', async ({ page, isMobile }) => {
  const id = crypto.randomUUID().slice(0, 8);
  const portfolio = `Portfolio ${id}`;
  await uploadNewAccount(page, `E2E ${id}`, portfolio);
  await expect(page.getByRole('region', { name: 'Výsledek nahrání' })).toBeVisible();

  await page.goto('/');
  const row = page.getByRole('table', { name: 'Portfolia' }).getByRole('row', { name: new RegExp(portfolio) });
  await expect(row).toContainText('10 000 Kč');
  await expect(
    page
      .getByRole('img', { name: /Graf hodnoty/ })
      .locator('canvas')
      .first(),
  ).toBeVisible();

  if (isMobile) await page.getByRole('button', { name: /Výběr:/ }).click();
  const selection = page.getByRole(isMobile ? 'dialog' : 'region', { name: 'Výběr portfolií' });
  await selection.getByRole('checkbox', { name: 'Vše' }).uncheck();
  if (isMobile) await selection.getByRole('button', { name: 'Použít' }).click();

  await expect(page.getByText('Vyberte alespoň jedno portfolio.')).toBeVisible();
});
