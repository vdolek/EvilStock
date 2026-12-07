import { defineConfig, devices } from '@playwright/test';

const baseURL = process.env['E2E_BASE_URL'] ?? 'http://127.0.0.1:5180';
const publishDirectory = '../../EvilStock.Host/bin/e2e';

// E2E_START_HOST=1 publishes the host in Release and serves the built SPA against PostgreSQL on 127.0.0.1:5433.
const hostServer = {
  command:
    `dotnet publish ../../EvilStock.Host --configuration Release --output ${publishDirectory} -p:OpenApiGenerateDocuments=false` +
    ` && cd ${publishDirectory} && dotnet EvilBrains.EvilStock.Host.dll`,
  url: `${baseURL}/health/ready`,
  timeout: 180_000,
  reuseExistingServer: false,
  stdout: 'ignore' as const,
  env: {
    ASPNETCORE_ENVIRONMENT: 'Production',
    ASPNETCORE_URLS: baseURL,
    EvilBrains__EvilStock__ConnectionString:
      process.env['E2E_CONNECTION_STRING'] ??
      'Host=127.0.0.1;Port=5433;Database=evilstock_e2e;Username=postgres;Password=postgres',
    EvilBrains__EvilStock__Hosting__HttpsRedirection: 'false',
  },
};

// A local browser outside Playwright's own download, such as a preinstalled Chromium.
const executablePath = process.env['E2E_CHROMIUM_PATH'];

export default defineConfig({
  testDir: 'e2e',
  forbidOnly: !!process.env['CI'],
  retries: process.env['CI'] ? 1 : 0,
  reporter: process.env['CI'] ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL,
    trace: 'on-first-retry',
    ...(executablePath ? { launchOptions: { executablePath } } : {}),
  },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'] } },
    { name: 'mobile', use: { ...devices['Pixel 7'] } },
  ],
  ...(process.env['E2E_START_HOST'] === '1' ? { webServer: hostServer } : {}),
});
