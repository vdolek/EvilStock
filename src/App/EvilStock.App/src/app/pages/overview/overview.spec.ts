import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, input } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, InvestmentHistoryItem, InvestmentPortfolioItem } from '../../api/generated/model';
import { LineChart } from '../../ui/line-chart/line-chart';
import { Overview } from './overview';
import { isoDay } from './period';

/** Stands in for the chart, which needs a canvas. */
@Component({ selector: 'app-line-chart', template: '' })
class ChartStub {
  readonly label = input<string>();
  readonly days = input<unknown>();
  readonly series = input<unknown>();
  readonly formatAxis = input<unknown>();
  readonly formatDay = input<unknown>();
  readonly tooltip = input<unknown>();
}

const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [
    { id: '0193a000-0000-7000-8000-000000000101', name: 'Akciové' },
    { id: '0193a000-0000-7000-8000-000000000102', name: 'Dluhopisové' },
  ],
};

const today = isoDay(new Date());

function portfolio(name: string, dataAsOf: string | null): InvestmentPortfolioItem {
  return {
    portfolioId: name,
    name,
    platform: 'Portu',
    account: 'Klasický',
    value: 120_000,
    invested: 100_000,
    profit: 20_000,
    timeWeightedReturn: 0.2,
    timeWeightedReturnAnnual: null,
    dataAsOf,
  };
}

function history(changes: Partial<InvestmentHistoryItem> = {}): InvestmentHistoryItem {
  const period = {
    from: '2026-01-02',
    to: today,
    deposits: 100_000,
    withdrawals: 0,
    profit: 20_000,
    timeWeightedReturn: 0.2,
    timeWeightedReturnAnnual: null,
    moneyWeightedReturn: 0.19,
    moneyWeightedReturnAnnual: null,
  };
  return {
    days: [{ day: today, value: 120_000, deposits: 0, withdrawals: 0, invested: 100_000, profit: 20_000 }],
    period,
    total: period,
    portfolios: [portfolio('Akciové', today)],
    assetsWithoutPrice: [],
    unpairedTransfers: [],
    pricesAsOf: null,
    ...changes,
  };
}

let http: HttpTestingController;

function historyRequest(): Promise<TestRequest['request']> {
  return waitFor(() => http.expectOne((request) => request.url === '/api/investment-history').request);
}

async function respondHistory(body: InvestmentHistoryItem = history()): Promise<TestRequest['request']> {
  const request = await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/investment-history'));
  request.flush(body);
  return request.request;
}

async function setup(accounts: AccountItem[] = [classic]) {
  await render(Overview, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    configureTestBed: (testBed) => {
      testBed.overrideComponent(Overview, { remove: { imports: [LineChart] }, add: { imports: [ChartStub] } });
    },
  });
  http = TestBed.inject(HttpTestingController);
  const request = await waitFor(() => http.expectOne('/api/accounts'));
  request.flush(accounts);
}

describe('Overview', () => {
  it('renders', async () => {
    await setup();
    await respondHistory();

    expect(screen.getByRole('heading', { level: 1, name: 'Přehled investic' })).toBeTruthy();
    expect(await screen.findByRole('table', { name: 'Portfolia' })).toBeTruthy();
  });

  it('offers an upload without a single portfolio', async () => {
    await setup([]);

    expect(await screen.findByRole('link', { name: 'Nahrát soubor' })).toBeTruthy();
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('asks for every portfolio by default and for the checked ones after unchecking one', async () => {
    await setup();
    expect((await respondHistory()).params.has('portfolioIds')).toBe(false);

    const tree = screen.getByRole('region', { name: 'Výběr portfolií' });
    await userEvent.setup().click(within(tree).getByRole('checkbox', { name: 'Dluhopisové' }));

    const request = await historyRequest();
    expect(request.params.getAll('portfolioIds')).toEqual(['0193a000-0000-7000-8000-000000000101']);
    expect(within(tree).getByRole('checkbox', { name: 'Klasický' })).toHaveProperty('indeterminate', true);
  });

  it('asks for nothing and prompts for a selection with nothing checked', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('checkbox', { name: 'Vše' }));

    expect(await screen.findByText('Vyberte alespoň jedno portfolio.')).toBeTruthy();
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('starts this year on the first of January of the end day', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Letos' }));

    const request = await historyRequest();
    expect(request.params.get('from')).toBe(`${today.slice(0, 4)}-01-01`);
    expect(request.params.get('to')).toBe(today);
  });

  it('refuses a custom period that starts after it ends', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Vlastní' }));
    await respondHistory();
    const from = screen.getByLabelText('Od');
    await user.clear(from);
    await user.type(from, '2099-01-01');
    from.dispatchEvent(new Event('change'));

    expect(await screen.findByText('Den Od musí být nejpozději v den Do.')).toBeTruthy();
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('warns about an account whose data are more than seven days older than the day', async () => {
    await setup();
    await respondHistory(
      history({ portfolios: [portfolio('Akciové', '2000-01-03'), portfolio('Dluhopisové', '2000-01-03')] }),
    );

    expect(await screen.findAllByText('Portu · Klasický má data jen k 3. 1. 2000.')).toHaveLength(1);
  });

  it('lists the assets without a price on showing them', async () => {
    await setup();
    await respondHistory(history({ assetsWithoutPrice: [{ symbol: 'XYZW', portfolio: 'Akciové' }] }));

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Zobrazit' }));

    expect(screen.getByText('XYZW v portfoliu Akciové')).toBeTruthy();
  });

  it('reloads the overview after downloading prices', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout ceny' }));
    const download = await waitFor(() => http.expectOne({ method: 'POST', url: '/api/price-downloads' }));
    download.flush({ skipped: false, sources: [] });

    await respondHistory();
  });
});
