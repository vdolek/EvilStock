import { expect, test } from './fixtures';

test('a greeting is added and appears in the list', async ({ page }) => {
  const text = `Ahoj ${crypto.randomUUID()}`;

  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1, name: 'Pozdravy' })).toBeVisible();

  await page.getByRole('textbox', { name: 'Nový pozdrav' }).fill(text);
  await page.getByRole('button', { name: 'Přidat' }).click();

  await expect(page.getByRole('list', { name: 'Seznam' }).getByText(text)).toBeVisible();
  await expect(page.getByRole('textbox', { name: 'Nový pozdrav' })).toHaveValue('');

  await page.reload();
  await expect(page.getByRole('list', { name: 'Seznam' }).getByText(text)).toBeVisible();
});

test('an unknown path shows the not-found page', async ({ page }) => {
  await page.goto('/neexistujici/stranka');

  await expect(page.getByRole('heading', { level: 1, name: 'Stránka nenalezena' })).toBeVisible();
  await page.getByRole('link', { name: 'Zpět na pozdravy' }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Pozdravy' })).toBeVisible();
});
