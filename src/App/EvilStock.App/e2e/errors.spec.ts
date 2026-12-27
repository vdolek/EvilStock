import { expect, test } from '@playwright/test';

// The response is made up here: the service worker must not answer in place of it.
test.use({ serviceWorkers: 'block' });

// Not the shared fixture: the browser logs a failed resource for the response the test makes fail.
test('a 500 of the API opens one dialog with the trace id in its details', async ({ page }) => {
  const trace = '0af7651916cd43dd8448eb211c80319c';
  await page.route('**/api/investment-history**', (route) =>
    route.fulfill({
      status: 500,
      contentType: 'application/problem+json',
      body: JSON.stringify({ status: 500, traceId: `00-${trace}-b7ad6b7169203331-01` }),
    }),
  );

  await page.goto('/');

  const dialog = page.getByRole('dialog', { name: 'Něco se pokazilo' });
  await expect(dialog).toHaveCount(1);
  await expect(dialog.getByText(trace)).toBeHidden();
  await dialog.getByRole('button', { name: 'Podrobnosti' }).click();
  await expect(dialog.getByText(trace)).toBeVisible();
  await expect(dialog.getByText('GET /api/investment-history')).toBeVisible();
});
