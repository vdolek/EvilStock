import { test as base, expect } from '@playwright/test';

export { expect };

// The seeded user of the host that `playwright.config.ts` starts; E2E_EMAIL and E2E_PASSWORD name another.
export const credentials = {
  email: process.env['E2E_EMAIL'] ?? 'e2e@example.com',
  password: process.env['E2E_PASSWORD'] ?? 'e2e-password-123',
};

// Chromium reports every 401 response as a failed resource; a signed-out visit expects them.
const unauthorized = 'the server responded with a status of 401';

export const test = base.extend<{ signedOut: boolean; consoleErrors: undefined }>({
  signedOut: [false, { option: true }],

  consoleErrors: [
    async ({ page, signedOut }, use) => {
      const errors: string[] = [];
      page.on('console', (message) => {
        if (message.type() === 'error' && !(signedOut && message.text().includes(unauthorized)))
          errors.push(message.text());
      });
      page.on('pageerror', (error) => errors.push(error.message));

      await use(undefined);

      expect(errors, 'the browser console has no errors, CSP violations included').toEqual([]);
    },
    { auto: true },
  ],
});
