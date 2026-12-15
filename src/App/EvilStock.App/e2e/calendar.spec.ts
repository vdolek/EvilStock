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

test('a day chosen in the calendar of Ke dni goes into the address', async ({ page }) => {
  const id = crypto.randomUUID().slice(0, 8);
  await uploadNewAccount(page, `E2E ${id}`, `Portfolio ${id}`);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();
  await page.goto('/?mode=portfolios');

  const day = await chooseTenthOfLastMonth(page, 'Vybrat den Ke dni', 'Ke dni');
  await expect(page).toHaveURL(new RegExp(`to=${day}`));

  const opener = page.getByRole('button', { name: 'Vybrat den Ke dni' });
  await opener.click();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog', { name: 'Ke dni' })).toBeHidden();
  await expect(opener).toBeFocused();

  const table = page.getByRole('table', { name: 'Portfolia' });
  const before = await table.boundingBox();
  await opener.click();
  await expect(page.getByRole('dialog', { name: 'Ke dni' })).toBeVisible();
  expect(await table.boundingBox(), 'the open calendar moves nothing on the page').toEqual(before);
  await page.getByRole('heading', { level: 1 }).click({ force: true });
  await expect(page.getByRole('dialog', { name: 'Ke dni' })).toBeHidden();

  await opener.click();
  const panel = page.getByRole('dialog', { name: 'Ke dni' });
  await panel.getByRole('button', { name: 'Dnes' }).focus();
  await page.keyboard.press('Tab');
  await expect(panel, 'focus leaving the calendar closes it').toBeHidden();
});

test('the calendar of Ke dni stays under its field when the page scrolls', async ({ page, isMobile }) => {
  test.skip(isMobile, 'A phone shows the calendar as a sheet at the bottom edge.');
  const id = crypto.randomUUID().slice(0, 8);
  await uploadNewAccount(page, `E2E ${id}`, `Portfolio ${id}`);
  await expect(page.getByRole('dialog', { name: 'Import je hotový' })).toBeVisible();
  await page.goto('/?mode=portfolios');
  await expect(page.getByRole('table', { name: 'Portfolia' })).toBeVisible();

  const opener = page.getByRole('button', { name: 'Vybrat den Ke dni' });
  await opener.click();
  const panel = page.getByRole('dialog', { name: 'Ke dni' });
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
  await page.goto('/import/employee-shares');
  await page.getByRole('button', { name: 'Nový účet IBI' }).click();
  const accountDialog = page.getByRole('dialog', { name: 'Nový účet IBI' });
  await accountDialog.getByRole('textbox', { name: /Název účtu/ }).fill(`E2E ${crypto.randomUUID().slice(0, 8)}`);
  await accountDialog.getByRole('button', { name: 'Založit účet' }).click();
  await page.getByRole('button', { name: 'Nový zápis' }).click();
  const dialog = page.getByRole('dialog', { name: 'Nový zápis' });

  const day = await chooseTenthOfLastMonth(page, 'Vybrat den Den', 'Den');
  const [year, month] = day.split('-').map(Number);
  await expect(dialog.getByRole('textbox', { name: /Den/ })).toHaveValue(`10. ${String(month)}. ${String(year)}`);

  await page.getByRole('button', { name: 'Vybrat den Den' }).click();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog', { name: 'Den' })).toBeHidden();
  await expect(dialog).toBeVisible();
});
