import { expect, test } from './fixtures';

// A browser fetches the manifest without credentials.
test.use({ storageState: { cookies: [], origins: [] }, signedOut: true });

test('the app is installable: the manifest and its icons are served', async ({ page, request }) => {
  await page.goto('/login');
  const href = await page.locator('link[rel="manifest"]').getAttribute('href');
  expect(href).toBeTruthy();

  const response = await request.get(href ?? '');
  expect(response.headers()['content-type']).toContain('application/manifest+json');

  const manifest = (await response.json()) as { display: string; icons: { src: string; sizes: string }[] };
  expect(manifest.display).toBe('standalone');
  expect(manifest.icons.map((icon) => icon.sizes)).toEqual(expect.arrayContaining(['192x192', '512x512']));

  for (const icon of manifest.icons) {
    const image = await request.get(icon.src);
    expect(image.headers()['content-type'], `${icon.src} is a PNG`).toBe('image/png');
  }
});
