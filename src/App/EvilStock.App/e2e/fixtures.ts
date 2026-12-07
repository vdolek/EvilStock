import { test as base, expect } from '@playwright/test';

export { expect };

export const test = base.extend<{ consoleErrors: undefined }>({
  consoleErrors: [
    async ({ page }, use) => {
      const errors: string[] = [];
      page.on('console', (message) => {
        if (message.type() === 'error') errors.push(message.text());
      });
      page.on('pageerror', (error) => errors.push(error.message));

      await use(undefined);

      expect(errors, 'the browser console has no errors, CSP violations included').toEqual([]);
    },
    { auto: true },
  ],
});
