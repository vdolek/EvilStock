import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { ShareTaxYearSetting, ShareTaxYearsItem } from '../../api/generated/model';
import { ShareTaxCard } from './share-tax-card';
import { parsePercent } from './share-tax';

const accountId = '0193a000-0000-7000-8000-000000000005';
const url = `/api/accounts/${accountId}/share-tax-years`;

const business: ShareTaxYearSetting = {
  method: 'Business',
  incomeTaxRate: 23,
  socialRate: 29.2,
  socialBase: 55,
  healthRate: 13.5,
  healthBase: 50,
  aboveSocialMaximum: false,
};

const years: ShareTaxYearsItem = {
  years: [
    { year: 2026, setting: null, marginal: null, income: 120_000, incomplete: true, tax: null },
    { year: 2025, setting: business, marginal: 0.4581, income: 100_000, incomplete: false, tax: 45_810 },
  ],
  defaults: [
    business,
    { ...business, method: 'Employment', socialRate: 7.1, socialBase: 100, healthRate: 4.5, healthBase: 100 },
    { ...business, method: 'Custom', socialRate: 0, socialBase: 0, healthRate: 0, healthBase: 0 },
  ],
};

async function respond(method: string, path: string, body: unknown, status = 200) {
  const controller = TestBed.inject(HttpTestingController);
  const request = await waitFor(() => controller.expectOne({ method, url: path }));
  request.flush(body as object, { status, statusText: String(status) });
  return request;
}

async function setup() {
  await render(ShareTaxCard, {
    providers: [provideHttpClient(), provideHttpClientTesting()],
    inputs: { accountId, accountName: 'Zaměstnavatel' },
  });
  await respond('GET', url, years);
}

describe('ShareTaxCard', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('lists the years with their rate, income and tax', async () => {
    await setup();

    const table = await screen.findByRole('table', { name: 'Zdanění přidělení po letech' });
    expect(within(table).getByText('Nenastaveno')).toBeTruthy();
    expect(within(table).getByText('45,81 %')).toBeTruthy();
    expect(within(table).getByText('45 810 Kč')).toBeTruthy();
    expect(screen.getByRole('status').textContent).toContain('Rok 2026');
  });

  it('sets a year with the defaults of the chosen method', async () => {
    const user = userEvent.setup();
    await setup();

    await user.click(await screen.findByRole('button', { name: 'Upravit sazbu roku 2026' }));
    const dialog = screen.getByRole('dialog', { name: 'Zdanění přidělení · 2026' });
    await user.click(within(dialog).getByRole('button', { name: 'Zaměstnání' }));
    expect(within(dialog).getByText('34,60 %')).toBeTruthy();
    await user.click(within(dialog).getByRole('button', { name: 'Uložit' }));

    const request = await respond('PUT', `${url}/2026`, years.years[0]);
    expect(request.request.body).toEqual({ ...years.defaults[1] });
    await respond('GET', url, years);
  });

  it('deletes a set year only after a confirmation', async () => {
    const user = userEvent.setup();
    await setup();

    await user.click(await screen.findByRole('button', { name: 'Smazat rok 2025' }));
    expect(screen.queryByRole('button', { name: 'Smazat rok 2026' }), 'a year without a setting').toBeNull();
    const dialog = screen.getByRole('dialog', { name: 'Smazat rok 2025?' });
    TestBed.inject(HttpTestingController).expectNone({ method: 'DELETE' });
    await user.click(within(dialog).getByRole('button', { name: 'Smazat rok' }));

    await respond('DELETE', `${url}/2025`, null, 204);
    await respond('GET', url, years);
  });

  it('takes a year that is already gone as deleted', async () => {
    const user = userEvent.setup();
    await setup();

    await user.click(await screen.findByRole('button', { name: 'Smazat rok 2025' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Smazat rok' }));

    await respond('DELETE', `${url}/2025`, {}, 404);
    await respond('GET', url, years);
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    });
  });
});

describe('parsePercent', () => {
  it('reads a percentage from 0 to 100 with at most three decimals', () => {
    expect(parsePercent('29,2')).toBe(29.2);
    expect(parsePercent(' 100 ')).toBe(100);
    expect(parsePercent('100,5')).toBeUndefined();
    expect(parsePercent('1,2345')).toBeUndefined();
    expect(parsePercent('-1')).toBeUndefined();
  });
});
