import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, TransactionItem, TransactionListItem } from '../../api/generated/model';
import { Transactions } from './transactions';

const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [{ id: '0193a000-0000-7000-8000-000000000101', name: 'Akciové' }],
};

function buy(day: string, symbol: string): TransactionItem {
  return {
    transactionIds: [`${day}-${symbol}`],
    day,
    kind: 'Buy',
    group: 'Buys',
    portfolioId: '0193a000-0000-7000-8000-000000000101',
    portfolio: 'Akciové',
    account: 'Klasický',
    platform: 'Portu',
    asset: { key: `stock-${symbol.toLowerCase()}`, name: `Fond ${symbol}`, symbol, kind: 'Fund' },
    quantity: 2,
    price: 1_500,
    amount: -3_000,
    currency: 'CZK',
    currencyAmount: -3_000,
    currencyPrice: 1_500,
    fee: 15,
  };
}

function list(items: TransactionItem[], total = items.length): TransactionListItem {
  return {
    from: '2026-01-02',
    to: '2026-12-15',
    summary: {
      bought: 3_000 * total,
      buys: total,
      sold: 0,
      sales: 0,
      realized: 0,
      deposits: 0,
      withdrawals: 0,
      income: 0,
      fees: 0,
    },
    groups: [{ group: 'Buys', count: total }],
    months: [
      { month: '2026-12-01', count: 1, bought: 3_000, sold: 0, deposits: 0, withdrawals: 0 },
      { month: '2026-11-01', count: total - 1, bought: 3_000 * (total - 1), sold: 0, deposits: 0, withdrawals: 0 },
    ],
    total,
    items,
    assets: [{ key: 'stock-vwce', name: 'Fond VWCE', symbol: 'VWCE', kind: 'Fund' }],
  };
}

let http: HttpTestingController;

async function respond(body: TransactionListItem): Promise<TestRequest['request']> {
  const request = await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/transactions'));
  request.flush(body);
  return request.request;
}

async function setup(address = '/') {
  await render(Transactions, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
  (await waitFor(() => http.expectOne('/api/accounts'))).flush([classic]);
  (await waitFor(() => http.expectOne('/api/tags'))).flush([]);
}

describe('Transactions', () => {
  it('renders the transactions by month', async () => {
    await setup();
    await respond(list([buy('2026-12-15', 'VWCE'), buy('2026-11-20', 'AAPL')]));

    const table = await screen.findByRole('table', { name: 'Transakce' });
    expect(screen.getByRole('heading', { level: 1, name: 'Transakce' })).toBeTruthy();
    expect(within(table).getByRole('columnheader', { name: /Prosinec 2026/ })).toBeTruthy();
    expect(within(table).getByRole('columnheader', { name: /Listopad 2026/ })).toBeTruthy();
    expect(within(table).getAllByText('poplatek')).toHaveLength(2);
  });

  it('adds the next page to the rows and starts again from the first after a change of the filter', async () => {
    await setup();
    expect((await respond(list([buy('2026-12-15', 'VWCE')], 2))).params.get('page')).toBe('1');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Načíst další' }));
    expect((await respond(list([buy('2026-11-20', 'AAPL')], 2))).params.get('page')).toBe('2');
    await waitFor(() => {
      expect(screen.getByText('Zobrazeno 2 z 2')).toBeTruthy();
    });
    expect(screen.queryByRole('button', { name: 'Načíst další' })).toBeNull();

    await user.click(screen.getByRole('button', { name: /Nákupy/ }));
    const request = await respond(list([buy('2026-12-15', 'VWCE')], 2));
    expect(request.params.get('page')).toBe('1');
    expect(request.params.getAll('groups')).toEqual(['Buys']);
    expect(TestBed.inject(Router).url).toBe('/?kinds=buys');
    await waitFor(() => {
      expect(screen.getByText('Zobrazeno 1 z 2')).toBeTruthy();
    });
  });
});
