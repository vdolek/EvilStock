import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import type { AccountItem, AssetDetailItem, TransactionListItem } from '../../api/generated/model';
import { Asset } from './asset';

const crypto: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Revolut',
  name: 'Hlavní',
  portfolios: [{ id: '0193a000-0000-7000-8000-000000000101', name: 'Krypto' }],
};

const detail: AssetDetailItem = {
  from: '2026-01-02',
  to: '2026-01-04',
  holding: {
    key: 'crypto-BTC',
    name: 'Bitcoin',
    symbol: 'BTC',
    kind: 'Crypto',
    quantity: 0.5,
    price: 2_000_000,
    value: 1_000_000,
    cost: 800_000,
    averageCost: 1_600_000,
    unrealized: 200_000,
    realized: 0,
    income: 0,
    profit: 150_000,
    totalProfit: 200_000,
    portfolios: [
      {
        portfolioId: '0193a000-0000-7000-8000-000000000101',
        name: 'Krypto',
        platform: 'Revolut',
        account: 'Hlavní',
        quantity: 0.5,
        value: 1_000_000,
        cost: 800_000,
        averageCost: 1_600_000,
        unrealized: 200_000,
        realized: 0,
        income: 0,
        profit: 150_000,
      },
    ],
  },
  days: [
    { day: '2026-01-02', price: 1_900_000, quantity: 0.5, averageCost: 1_600_000, value: 950_000, profit: 100_000 },
    { day: '2026-01-03', price: 1_950_000, quantity: 0.5, averageCost: 1_600_000, value: 975_000, profit: 125_000 },
    { day: '2026-01-04', price: 2_000_000, quantity: 0.5, averageCost: 1_600_000, value: 1_000_000, profit: 150_000 },
  ],
  trades: [],
  selectionValue: 4_000_000,
};

const noTransactions: TransactionListItem = {
  from: '2026-01-02',
  to: '2026-01-04',
  summary: {
    bought: 0,
    buys: 0,
    sold: 0,
    sales: 0,
    realized: 0,
    deposits: 0,
    withdrawals: 0,
    income: 0,
    fees: 0,
  },
  groups: [],
  months: [],
  total: 0,
  items: [],
  assets: [],
};

let http: HttpTestingController;

async function setup() {
  await render(Asset, {
    inputs: { key: 'crypto-BTC' },
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  http = TestBed.inject(HttpTestingController);
  (await waitFor(() => http.expectOne('/api/accounts'))).flush([crypto]);
  (await waitFor(() => http.expectOne('/api/tags'))).flush([]);
}

describe('Asset', () => {
  it('renders the asset with its portfolios and asks for its transactions', async () => {
    await setup();
    (await waitFor(() => http.expectOne((request) => request.url === '/api/assets/crypto-BTC'))).flush(detail);

    expect(await screen.findByRole('heading', { level: 1, name: 'Bitcoin' })).toBeTruthy();
    expect(screen.getByText('25,0 % výběru')).toBeTruthy();
    const portfolios = screen.getByRole('table', { name: 'Portfolia s BTC' });
    expect(within(portfolios).getByRole('rowheader', { name: 'Revolut · Hlavní' })).toBeTruthy();

    const transactions = await waitFor(() => http.expectOne((request) => request.url === '/api/transactions'));
    expect(transactions.request.params.get('assetKey')).toBe('crypto-BTC');
    transactions.flush(noTransactions);
    expect(await screen.findByText('V období tu není žádná transakce.')).toBeTruthy();
  });

  it('says so when the selection has no such asset', async () => {
    await setup();
    (await waitFor(() => http.expectOne((request) => request.url === '/api/assets/crypto-BTC'))).flush(null, {
      status: 404,
      statusText: 'Not Found',
    });

    expect(await screen.findByText('Takové aktivum ve výběru není.')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Zpět na Přehled' })).toBeTruthy();
  });
});
