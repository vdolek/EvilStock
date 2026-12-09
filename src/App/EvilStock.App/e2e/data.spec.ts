import { expect, test } from './fixtures';
import { portuExport } from './portu-export';

test('an uploaded export of a new account shows its result and its row in the latest runs', async ({ page }) => {
  const id = crypto.randomUUID().slice(0, 8);
  const account = `E2E ${id}`;

  await page.goto('/data');
  await expect(page.getByRole('heading', { level: 1, name: 'Data' })).toBeVisible();

  await page.getByRole('button', { name: 'Nový účet' }).click();
  await page.getByRole('textbox', { name: 'Název nového účtu Portu' }).fill(account);
  await page.getByRole('button', { name: 'Založit účet' }).click();
  await expect(page.getByRole('combobox', { name: /Účet/ })).toHaveValue(/.+/);
  await expect(page.getByRole('combobox', { name: /Účet/ }).locator('option:checked')).toHaveText(`Portu · ${account}`);

  await page.getByRole('button', { name: /Vybrat soubor/ }).setInputFiles({
    name: 'portu.csv',
    mimeType: 'text/csv',
    buffer: portuExport(`Portfolio ${id}`),
  });
  await page.getByRole('button', { name: 'Nahrát', exact: true }).click();

  const result = page.getByRole('region', { name: 'Výsledek nahrání' });
  await expect(result.getByText(`Data účtu Portu · ${account} jsou k`)).toBeVisible();

  const runs = page.getByRole('table', { name: 'Poslední běhy' });
  await expect(runs.getByRole('row', { name: new RegExp(`Portu · ${account}`) })).toContainText('V pořádku');
});

test('an unknown path shows the not-found page', async ({ page }) => {
  await page.goto('/neexistujici/stranka');

  await expect(page.getByRole('heading', { level: 1, name: 'Stránka nenalezena' })).toBeVisible();
  await page.getByRole('link', { name: 'Zpět na přehled' }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Přehled investic' })).toBeVisible();
});
