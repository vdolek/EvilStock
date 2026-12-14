import { type Page, expect } from '@playwright/test';
import { portuExport } from './portu-export';

/** Creates a Portu account and uploads an export of one portfolio into it from the Data page. */
export async function uploadNewAccount(page: Page, account: string, portfolio: string): Promise<void> {
  await page.goto('/data');
  await expect(page.getByRole('heading', { level: 1, name: 'Data' })).toBeVisible();

  const upload = page.getByRole('region', { name: 'Nahrát soubor' });
  await upload.getByRole('button', { name: 'Nový účet' }).click();
  await upload.getByRole('textbox', { name: 'Název nového účtu Portu' }).fill(account);
  await upload.getByRole('button', { name: 'Založit účet' }).click();
  await expect(upload.getByRole('combobox', { name: /Účet/ }).locator('option:checked')).toHaveText(
    `Portu · ${account}`,
  );

  await upload.getByRole('button', { name: /Vybrat soubor/ }).setInputFiles({
    name: 'portu.csv',
    mimeType: 'text/csv',
    buffer: portuExport(portfolio),
  });
  await upload.getByRole('button', { name: 'Nahrát', exact: true }).click();
}
