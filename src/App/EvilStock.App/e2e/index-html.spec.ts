import { expect, test } from './fixtures';

test.use({ storageState: { cookies: [], origins: [] }, signedOut: true });

for (const path of ['/', '/settings/account']) {
  test(`${path} answers index.html compressed and revalidated on every load`, async ({ request }) => {
    const response = await request.get(path, { headers: { 'Accept-Encoding': 'br' } });

    expect(response.headers()['content-type']).toBe('text/html');
    expect(response.headers()['content-encoding']).toBe('br');
    expect(response.headers()['cache-control'], 'no browser keeps the version before a deployment').toBe('no-cache');

    const repeated = await request.get(path, {
      headers: { 'Accept-Encoding': 'br', 'If-None-Match': response.headers()['etag'] ?? '' },
    });
    expect(repeated.status(), 'an unchanged page is not sent again').toBe(304);
  });
}
