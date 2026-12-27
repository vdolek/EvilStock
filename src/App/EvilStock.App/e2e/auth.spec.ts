import { credentials, expect, test } from './fixtures';

test.use({ storageState: { cookies: [], origins: [] }, signedOut: true });

test('a page opened signed out signs in, returns to it and signs out', async ({ page }) => {
  await page.goto('/settings/account');

  await expect(page).toHaveURL(/\/login\?return=%2Fsettings%2Faccount$/);
  await page.getByRole('textbox', { name: 'E-mail' }).fill(credentials.email);
  await page.getByLabel('Heslo', { exact: true }).fill(credentials.password);
  await page.getByRole('button', { name: 'Přihlásit se' }).click();

  await expect(page.getByRole('heading', { level: 1, name: 'Účet' })).toBeAttached();
  await expect(page).toHaveURL(/\/settings\/account$/);

  await page.goto('/settings');
  await page.getByRole('main').getByRole('button', { name: 'Odhlásit' }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Přihlášení' })).toBeVisible();

  await page.goto('/');
  await expect(page).toHaveURL(/\/login$/);
});
