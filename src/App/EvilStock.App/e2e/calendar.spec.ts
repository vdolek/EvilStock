import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { uploadNewAccount } from './upload';

const monthNames = new Intl.DateTimeFormat('cs-CZ', { month: 'long', day: 'numeric', timeZone: 'UTC' });

/** The tenth of the month before today's in Prague, in the API's form and as the calendar names its day. */
function tenthOfLastMonth(): { day: string; name: string } {
  const [year = 0, month = 1] = new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Prague' })
    .format(new Date())
    .split('-')
    .map(Number);
  const tenth = new Date(Date.UTC(year, month - 2, 10));
  return { day: tenth.toISOString().slice(0, 10), name: monthNames.format(tenth) };
}

async function chooseTenthOfLastMonth(page: Page, opener: string, calendar: string): Promise<string> {
  const { day, name } = tenthOfLastMonth();
  await page.getByRole('button', { name: opener }).click();
  const panel = page.getByRole('dialog', { name: calendar });
  await expect(panel).toBeVisible();
  await expect(panel.getByRole('button', { name: 'Další měsíc' })).toBeDisabled();
  await panel.getByRole('button', { name: 'Předchozí měsíc' }).click();
  await panel.getByRole('button', { name, exact: true }).click();
  await expect(panel).toBeHidden();
  await expect(page.getByRole('button', { name: opener })).toBeFocused();
  return day;
}

/** The first of the month of today in Prague, in the API's form and as the calendar names its day. */
function firstOfThisMonth(): { day: string; name: string } {
  const [year = 0, month = 1] = new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Prague' })
    .format(new Date())
    .split('-')
    .map(Number);
  const first = new Date(Date.UTC(year, month - 1, 1));
  return { day: first.toISOString().slice(0, 10), name: monthNames.format(first) };
}

async function openCustomPeriod(page: Page, isMobile: boolean): Promise<void> {
  const id = crypto.randomUUID().slice(0, 8);
  await uploadNewAccount(page, `E2E ${id}`, `Portfolio ${id}`);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();
  await page.goto('/?mode=portfolios');
  if (isMobile) await page.getByRole('button', { name: /^Období:/ }).click();
  await page.getByRole('button', { name: 'Vlastní', exact: true }).click();
  await expect(page).toHaveURL(/period=custom/);
}

test('a range chosen by two clicks in the calendar goes into the address', async ({ page, isMobile }) => {
  await openCustomPeriod(page, isMobile);
  const start = tenthOfLastMonth();
  const end = firstOfThisMonth();
  const opener = page.getByRole('button', { name: 'Vybrat období v kalendáři' });

  await opener.click();
  const panel = page.getByRole('dialog', { name: 'Vlastní období' });
  await expect(panel).toBeVisible();
  await panel.getByRole('button', { name: 'Dny', exact: true }).click();
  await expect(panel.getByRole('button', { name: 'Další měsíc' })).toBeDisabled();
  if (isMobile) {
    await panel.getByRole('button', { name: 'Předchozí měsíc' }).click();
    await panel.getByRole('button', { name: start.name, exact: true }).click();
    await panel.getByRole('button', { name: start.name, exact: true }).click();
    await expect(panel.getByRole('button', { name: 'Použít' })).toBeEnabled();
  }
  await panel.getByRole('button', { name: start.name, exact: true }).click();
  if (isMobile) {
    await expect(panel.getByRole('button', { name: 'Použít' }), 'a started range drops the one chosen').toBeDisabled();
    await panel.getByRole('button', { name: 'Další měsíc' }).click();
  }
  await panel.getByRole('button', { name: end.name, exact: true }).click();
  if (isMobile) await panel.getByRole('button', { name: 'Použít' }).click();
  await expect(panel).toBeHidden();
  await expect(opener).toBeFocused();
  await expect(page).toHaveURL(new RegExp(`from=${start.day}(&to=${end.day})?$`));

  await opener.click();
  await expect(
    panel.locator('calendar-month').locator('button[tabindex="0"]'),
    'the day that Tab reaches lies in a month shown',
  ).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(panel).toBeHidden();
  await expect(opener).toBeFocused();

  const table = page.getByRole('table', { name: 'Portfolia' });
  const before = await table.boundingBox();
  await opener.click();
  await expect(panel).toBeVisible();
  expect(await table.boundingBox(), 'the open calendar moves nothing on the page').toEqual(before);
  await page.getByRole('heading', { level: 1 }).click({ force: true });
  await expect(panel).toBeHidden();
  await expect(page).toHaveURL(new RegExp(`from=${start.day}(&to=${end.day})?$`));
});

test('the field of a custom range and the periods stay over the overview on a narrow desktop and the page does not scroll sideways', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'A phone puts the field on a row of its own.');
  await page.setViewportSize({ width: 900, height: 800 });
  await openCustomPeriod(page, isMobile);

  const [search, field, periods] = await Promise.all([
    page.getByRole('searchbox', { name: 'Hledat portfolio nebo účet' }).boundingBox(),
    page.getByRole('group', { name: 'Vlastní období' }).boundingBox(),
    page.getByRole('button', { name: 'Od začátku', exact: true }).boundingBox(),
  ]);
  for (const box of [field, periods]) {
    expect(box?.x, 'the controls of the period wrap instead of reaching left of the overview').toBeGreaterThanOrEqual(
      search?.x ?? 0,
    );
  }

  const searchbox = page.getByRole('searchbox', { name: 'Hledat portfolio nebo účet' });
  const chart = page.getByRole('img', { name: /Graf hodnoty/ });
  for (const [width, beside] of [
    [800, false],
    [1024, true],
  ] as const) {
    await page.setViewportSize({ width, height: 800 });
    await expect
      .poll(
        async () => {
          const [panel, graph] = await Promise.all([searchbox.boundingBox(), chart.boundingBox()]);
          return (graph?.x ?? 0) > (panel?.x ?? 0) + (panel?.width ?? 0);
        },
        `the selection stands ${beside ? 'beside' : 'above'} the overview at ${String(width)} px`,
      )
      .toBe(beside);
    expect((await chart.boundingBox())?.width ?? 0, 'the chart keeps a usable width').toBeGreaterThan(300);
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth),
      'the page does not scroll sideways',
    ).toBeLessThanOrEqual(0);
  }
});

test('the calendar of the range stays under its field when the page scrolls', async ({ page, isMobile }) => {
  test.skip(isMobile, 'A phone shows the calendar as a sheet at the bottom edge.');
  await openCustomPeriod(page, isMobile);
  await expect(page.getByRole('table', { name: 'Portfolia' })).toBeVisible();

  const opener = page.getByRole('button', { name: 'Vybrat období v kalendáři' });
  await opener.click();
  const panel = page.getByRole('dialog', { name: 'Vlastní období' });
  await expect(panel).toBeVisible();
  const gap = async () => {
    const [field, calendar] = await Promise.all([opener.boundingBox(), panel.boundingBox()]);
    return field && calendar ? Math.round(calendar.y - field.y) : undefined;
  };
  const before = await gap();
  for (const distance of [40, 40, -30]) {
    await page.mouse.wheel(0, distance);
    await expect.poll(gap, 'the calendar keeps its place under the field').toBe(before);
  }
});

test('the calendar works inside the dialog of a share entry and Escape leaves the dialog open', async ({ page }) => {
  // An account of a stock verified at Yahoo, which the test cannot reach.
  const account = {
    id: '0193a000-0000-7000-8000-0000000000e2',
    platform: 'EmployeeShares',
    name: 'E2E',
    portfolios: [],
    share: { symbol: 'E2E', name: 'E2E Inc.', exchange: 'NYSE', currency: 'USD' },
  };
  await page.route('**/api/accounts', (route) => route.fulfill({ json: [account] }));
  await page.route(`**/api/accounts/${account.id}/share-entries`, (route) =>
    route.fulfill({ json: { held: 0, entries: [] } }),
  );
  await page.route(`**/api/accounts/${account.id}/share-tax-years`, (route) =>
    route.fulfill({ json: { years: [], defaults: [] } }),
  );
  await page.goto('/import/employee-shares');
  await page.getByRole('button', { name: 'Nový zápis' }).click();
  const dialog = page.getByRole('dialog', { name: 'Nový zápis' });

  const day = await chooseTenthOfLastMonth(page, 'Vybrat den Den', 'Den');
  const [year, month] = day.split('-').map(Number);
  await expect(dialog.getByRole('textbox', { name: /Den/ })).toHaveValue(`10. ${String(month)}. ${String(year)}`);

  await page.getByRole('button', { name: 'Vybrat den Den' }).click();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog', { name: 'Den' })).toBeHidden();
  await expect(dialog).toBeVisible();

  await page.getByRole('button', { name: 'Vybrat den Den' }).click();
  const panel = page.getByRole('dialog', { name: 'Den' });
  await panel.getByRole('button', { name: 'Dnes' }).focus();
  await page.keyboard.press('Tab');
  await expect(panel, 'focus leaving the calendar closes it').toBeHidden();
});
