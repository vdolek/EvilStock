import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { TaxReportItem, TaxSectionItem } from '../../api/generated/model';
import { Taxes } from './taxes';

function section(category: 'Securities' | 'Crypto', changes: Partial<TaxSectionItem> = {}): TaxSectionItem {
  return {
    category,
    income: 0,
    limitIncome: 0,
    limit: 100_000,
    withinLimit: true,
    exempt: 0,
    taxableIncome: 0,
    expenses: 0,
    base: 0,
    tax: 0,
    sales: [],
    ...changes,
  };
}

function report(changes: Partial<TaxReportItem> = {}): TaxReportItem {
  return {
    years: [2026, 2025],
    year: 2026,
    yearOpen: true,
    rate: 'Uniform',
    taxRate: 23,
    rateOptions: [
      { kind: 'Daily', available: true, provisional: false, estimate: 3_100, better: false },
      { kind: 'Uniform', available: true, provisional: true, estimate: 2_900, better: true },
    ],
    securities: section('Securities', {
      income: 160_000,
      limitIncome: 160_000,
      withinLimit: false,
      exempt: 40_000,
      taxableIncome: 120_000,
      expenses: 107_000,
      base: 13_000,
      tax: 2_990,
    }),
    crypto: section('Crypto', { income: 20_000, limitIncome: 20_000, exempt: 20_000 }),
    foreign: { gross: 1_000, withheld: 150, credit: 150, tax: 150, toPay: 0, countries: [] },
    shares: { income: 0, tax: 0, grants: [] },
    filing: [
      { line: 'SecuritiesIncome', attachment: 2, row: 'D', value: 120_000 },
      { line: 'OtherIncome', attachment: 2, row: '207', value: 120_000 },
    ],
    warnings: [
      { kind: 'AutomaticSale', symbol: 'VWCE', accountName: 'Invest', day: '2026-02-14' },
      { kind: 'ProvisionalRate' },
    ],
    estimate: 2_900,
    ...changes,
  };
}

let http: HttpTestingController;

function respond(body: TaxReportItem = report()): Promise<TestRequest['request']> {
  return waitFor(() => {
    TestBed.tick();
    const requests = http
      .match((candidate) => candidate.url === '/api/tax-report')
      .filter((request) => !request.cancelled);
    expect(requests.length).toBeGreaterThan(0);
    for (const request of requests) request.flush(body);
    return requests[requests.length - 1].request;
  });
}

async function setup(address = '/') {
  const view = await render(Taxes, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
  TestBed.tick();
  return view;
}

describe('Taxes', () => {
  it('renders the tiles, the warnings and the rows of the return', async () => {
    await setup();
    await respond();

    expect(screen.getByRole('heading', { level: 1, name: 'Daně' })).toBeTruthy();
    const rows = await screen.findByRole('table', { name: 'Do přiznání' });
    expect(within(rows).getByRole('rowheader', { name: 'Příloha 2 · ř. 207' })).toBeTruthy();
    expect(screen.getByRole('meter', { name: 'Limit cenných papírů' }).getAttribute('aria-valuenow')).toBe('100000');
    expect(screen.getByText(/VWCE · Invest · 14\. 2\. 2026/)).toBeTruthy();
  });

  it('asks for the rate, the year and the tax rate chosen and keeps them in the address', async () => {
    const user = userEvent.setup();
    await setup('/?year=2026');
    const first = await respond();
    expect(first.params.get('year')).toBe('2026');

    await user.click(await screen.findByRole('button', { name: /Denní kurz ČNB/ }));
    const daily = await respond(report({ rate: 'Daily' }));
    expect(daily.params.get('rate')).toBe('Daily');

    await user.selectOptions(screen.getByRole('combobox', { name: 'Sazba daně' }), '15');
    const lower = await respond(report({ rate: 'Daily', taxRate: 15 }));
    expect(lower.params.get('taxRate')).toBe('15');
    expect(TestBed.inject(Router).url).toBe('/?year=2026&rate=daily&taxRate=15');
  });

  it('keeps the last report and its controls when a recalculation fails', async () => {
    const user = userEvent.setup();
    await setup();
    await respond();

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Rok' }), '2025');
    await waitFor(() => {
      TestBed.tick();
      const request = http.expectOne((candidate) => candidate.url === '/api/tax-report');
      request.flush({ title: 'Failed' }, { status: 500, statusText: 'Server Error' });
    });

    expect(await screen.findByText(/Daně se nepodařilo přepočítat/)).toBeTruthy();
    expect(screen.getByRole('combobox', { name: 'Rok' })).toBeTruthy();
  });

  it('offers the current year when the year of the address fails', async () => {
    const user = userEvent.setup();
    await setup('/?year=2030');
    await waitFor(() => {
      TestBed.tick();
      const requests = http
        .match((candidate) => candidate.url === '/api/tax-report')
        .filter((request) => !request.cancelled);
      expect(requests.length).toBeGreaterThan(0);
      for (const request of requests) request.flush({ title: 'Invalid' }, { status: 400, statusText: 'Bad Request' });
    });

    await user.click(await screen.findByRole('button', { name: 'Aktuální rok' }));
    await respond();
    expect(TestBed.inject(Router).url).toBe('/');
  });
});
