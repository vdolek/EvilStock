// Screenshots of pages for a pull request (docs/visual-proof.md): every target signed in at the desktop and the
// mobile size, as <out-dir>/<name>-desktop.png and <name>-mobile.png.
//
//   node screenshots.ts <url> <out-dir> <name>=<path> [<name>=<path> ...]
//
// <url> is the running app. SCREENSHOTS_EMAIL and SCREENSHOTS_PASSWORD name another user than the development seed,
// E2E_CHROMIUM_PATH another browser than Playwright's own. Fails on a wrong argument, a refused sign-in, a page that
// does not answer, a page that ends elsewhere than at its path and a page that threw.
import { chromium } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { join } from 'node:path';

const [url, outDir, ...targets] = process.argv.slice(2);
const pages = targets.map((target) => /^(?<name>[\w-]+)=(?<path>\/.*)$/.exec(target)?.groups);

if (!url || !outDir || pages.length === 0 || pages.includes(undefined)) {
  console.error('usage: node screenshots.ts <url> <out-dir> <name>=</path> [<name>=</path> ...]');
  process.exit(2);
}

const sizes = [
  { size: 'desktop', viewport: { width: 1440, height: 900 }, mobile: false },
  { size: 'mobile', viewport: { width: 390, height: 844 }, mobile: true },
];

const executablePath = process.env['E2E_CHROMIUM_PATH'];
const browser = await chromium.launch(executablePath ? { executablePath } : {});
const broken: string[] = [];

try {
  await mkdir(outDir, { recursive: true });

  // The development certificate is self-signed.
  const common = { baseURL: url, ignoreHTTPSErrors: true };

  // One sign-in for both sizes: the host allows five a minute.
  const signedIn = await browser.newContext(common);
  const response = await signedIn.request.post('/api/auth/login', {
    data: {
      email: process.env['SCREENSHOTS_EMAIL'] ?? 'dev@example.com',
      password: process.env['SCREENSHOTS_PASSWORD'] ?? 'development-password',
    },
  });
  if (!response.ok()) throw new Error(`the sign-in answered ${String(response.status())}`);
  const storageState = await signedIn.storageState();

  for (const { size, viewport, mobile } of sizes) {
    const context = await browser.newContext({
      ...common,
      storageState,
      viewport,
      deviceScaleFactor: 2,
      isMobile: mobile,
      hasTouch: mobile,
    });

    for (const { name = '', path = '' } of pages.filter((page) => page !== undefined)) {
      const page = await context.newPage();
      page.on('pageerror', (error) => broken.push(`${name}-${size}: ${error.message}`));

      await page.goto(path, { waitUntil: 'networkidle' });
      const { pathname } = new URL(page.url());
      if (pathname !== new URL(path, url).pathname) broken.push(`${name}-${size}: ended at ${pathname}`);

      const file = join(outDir, `${name}-${size}.png`);
      await page.screenshot({ path: file, animations: 'disabled' });
      console.log(file);
      await page.close();
    }
  }
} finally {
  await browser.close();
}

if (broken.length > 0) {
  console.error(`broken pages:\n${broken.join('\n')}`);
  process.exit(1);
}
