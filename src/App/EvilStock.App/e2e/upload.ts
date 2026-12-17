import { type Page, expect } from '@playwright/test';
import { portuExport } from './portu-export';

/**
 * Creates a Portu account and uploads an export of one portfolio into it from the Portu page. The account then holds
 * one portfolio, which the app shows under the account name.
 */
export async function uploadNewAccount(page: Page, account: string, portfolio: string): Promise<void> {
  await page.goto('/import/portu');
  await expect(page.getByRole('heading', { level: 1, name: 'Portu' })).toBeAttached();

  const upload = page.getByRole('region', { name: 'Nahrát soubor' });
  await upload.getByRole('button', { name: 'Nový účet' }).click();
  const dialog = page.getByRole('dialog', { name: 'Nový účet Portu' });
  await dialog.getByRole('textbox', { name: /Název účtu/ }).fill(account);
  await dialog.getByRole('button', { name: 'Založit účet' }).click();
  // The card names the platform's only account and offers a choice among more.
  await expect(
    upload
      .getByText(`Do účtu ${account}`)
      .or(upload.getByRole('combobox', { name: /Účet/ }).locator('option:checked', { hasText: account })),
  ).toBeAttached();

  await upload.getByRole('button', { name: /Vybrat soubor/ }).setInputFiles({
    name: 'portu.csv',
    mimeType: 'text/csv',
    buffer: portuExport(portfolio),
  });
  await upload.getByRole('button', { name: 'Nahrát', exact: true }).click();
}
