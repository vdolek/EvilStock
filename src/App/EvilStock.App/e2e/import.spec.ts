import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

test('an uploaded export of a new account shows its result and its row in the run history', async ({ page }) => {
  const id = crypto.randomUUID().slice(0, 8);
  const account = `E2E ${id}`;

  await uploadNewAccount(page, account, `Portfolio ${id}`);

  const result = page.getByRole('dialog', { name: 'Import je hotový' });
  // Portu names the account once it has more than one.
  await expect(result.getByText(new RegExp(`Data účtu Portu( · ${account})? jsou k`))).toBeVisible();

  const runs = page.getByRole('table', { name: 'Historie běhů' });
  await expect(runs.getByRole('row', { name: new RegExp(`Portu( · ${account})?`) }).first()).toContainText('V pořádku');
});

test('an unknown path shows the not-found page', async ({ page }) => {
  await page.goto('/neexistujici/stranka');

  await expect(page.getByRole('heading', { level: 1, name: 'Stránka nenalezena' })).toBeVisible();
  await page.getByRole('link', { name: 'Zpět na přehled' }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Přehled investic' })).toBeVisible();
});
