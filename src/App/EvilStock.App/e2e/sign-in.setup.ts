import { test as setup, expect } from '@playwright/test';
import { storageState } from '../playwright.config';
import { credentials } from './fixtures';

setup('sign in the seeded user', async ({ request }) => {
  const response = await request.post('/api/auth/login', { data: credentials });
  expect(response.status(), 'the seeded user signs in').toBe(200);

  await request.storageState({ path: storageState });
});
