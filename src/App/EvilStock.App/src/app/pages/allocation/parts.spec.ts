import type { AllocationItem, AllocationPartItem } from '../../api/generated/model';
import { PortfolioNames } from '../../investments/names';
import { type PartContext, breakdown } from './parts';

function item(parts: AllocationPartItem[], total = 1000): AllocationItem {
  return { from: '2026-01-01', to: '2026-12-16', total, parts, days: [], totals: [], assetsWithoutPrice: [] };
}

const names = new PortfolioNames([
  {
    id: 'a',
    platform: 'Portu',
    name: 'Klasický',
    portfolios: [
      { id: 'p1', name: 'Akciové' },
      { id: 'p2', name: 'Dluhopisové' },
    ],
  },
  { id: 'b', platform: 'Portu', name: 'DIP', portfolios: [{ id: 'p3', name: 'DIP' }] },
]);

function context(by: PartContext['by']): PartContext {
  return {
    by,
    names,
    selection: { period: 'year' },
    portfolios: (ids) => ({ mode: 'portfolios', portfolios: ids.join(',') }),
  };
}

describe('breakdown', () => {
  it('colours the asset kinds by kind and links each to its filter of the Aktiva table', () => {
    const result = breakdown(
      item([
        { key: 'Crypto', kind: 'Crypto', value: 600 },
        { key: 'Fund', kind: 'Fund', value: 400 },
      ]),
      context('kind'),
    );

    expect(result.rows.map((row) => [row.name, row.tone, row.share])).toEqual([
      ['Krypto', 'part-3', 0.6],
      ['ETF a fondy', 'part-1', 0.4],
    ]);
    expect(result.rows[1].link).toEqual({
      commands: ['/'],
      queryParams: { period: 'year', table: 'assets', kinds: 'securities' },
    });
    expect(result.donut).toBe(true);
  });

  it('colours the currencies by currency, names them and links each to its filter of the Aktiva table', () => {
    const parts: AllocationPartItem[] = [
      { key: 'GBP', kind: 'Currency', name: 'Britská libra', symbol: 'GBP', value: 400 },
      { key: 'Crypto', kind: 'Crypto', value: 300 },
      { key: 'USD', kind: 'Currency', name: 'Americký dolar', symbol: 'USD', value: 200 },
      { key: 'CHF', kind: 'Currency', name: 'CHF', symbol: 'CHF', value: 100 },
    ];
    const result = breakdown(
      {
        ...item(parts),
        currencyEffect: {
          profit: 0,
          price: 0,
          income: 0,
          fx: 0,
          fxDays: [],
          parts: [
            { key: 'GBP', assetCount: 2, cash: 50, profit: 0, price: 0, income: 0 },
            { key: 'Crypto', assetCount: 3, cash: 0, profit: 0, price: 0, income: 0 },
            { key: 'USD', assetCount: 1, cash: 0, profit: 0, price: 0, income: 0 },
            { key: 'CHF', assetCount: 1, cash: 0, profit: 0, price: 0, income: 0 },
          ],
        },
      },
      context('currency'),
    );

    expect(result.rows.map((row) => [row.name, row.tone, row.detail, row.cash])).toEqual([
      ['Britská libra (GBP)', 'part-5', '2 aktiva', 50],
      ['Krypto', 'part-3', '3 aktiva', undefined],
      ['Americký dolar (USD)', 'part-4', '1 aktivum', undefined],
      ['CHF', 'part-6', '1 aktivum', undefined],
    ]);
    expect(result.rows[1].link).toEqual({
      commands: ['/'],
      queryParams: { period: 'year', table: 'assets', currencies: 'crypto' },
    });
  });

  it('gives the fifth other currency a colour of an absent fixed currency', () => {
    const codes = ['CZK', 'EUR', 'USD', 'GBP', 'CHF', 'PLN', 'HUF', 'SEK'];
    const result = breakdown(
      item(codes.map((code, index) => ({ key: code, kind: 'Currency' as const, symbol: code, value: 100 - index }))),
      context('currency'),
    );

    expect(result.rows.map((row) => row.tone)).toEqual([
      'part-1',
      'part-2',
      'part-4',
      'part-5',
      'part-6',
      'part-7',
      'part-8',
      'part-3',
    ]);
  });

  it('folds the parts past the eighth into Ostatní and draws no donut', () => {
    const parts = Array.from({ length: 10 }, (_, index) => ({
      key: `Stock-S${String(index)}`,
      kind: 'Stock' as const,
      symbol: `S${String(index)}`,
      name: `Akcie ${String(index)}`,
      value: 100 - index,
    }));

    const result = breakdown(item(parts), context('asset'));

    expect(result.rows).toHaveLength(8);
    expect(result.rest.map((row) => [row.key, row.tone])).toEqual([
      ['Stock-S8', 'part-other'],
      ['Stock-S9', 'part-other'],
    ]);
    expect(result.other).toEqual({ value: 183, share: 0.183 });
    expect(result.donut).toBe(false);
  });

  it('folds by the order of the response, so that a part sold by the end leaves its colour and place empty', () => {
    const parts = Array.from({ length: 9 }, (_, index) => ({
      key: `Stock-S${String(index)}`,
      kind: 'Stock' as const,
      symbol: `S${String(index)}`,
      value: index === 3 ? 0 : 100 - index,
    }));

    const result = breakdown(item(parts), context('asset'));

    expect(result.rows.map((row) => row.tone)).toEqual([
      'part-1',
      'part-2',
      'part-3',
      'part-5',
      'part-6',
      'part-7',
      'part-8',
    ]);
    expect(result.rest.map((row) => row.key)).toEqual(['Stock-S8']);
    expect(result.donut).toBe(false);
  });

  it('lists every overlapping tag without a donut and sums their shares', () => {
    const tags = Array.from({ length: 9 }, (_, index) => ({
      key: `t${String(index)}`,
      name: `Štítek ${String(index)}`,
      portfolioIds: ['p1'],
      value: 500,
    }));

    const result = breakdown(item(tags), context('tag'));

    expect(result.rows).toHaveLength(9);
    expect(result.rows[8].tone).toBe('part-other');
    expect(result.other).toBeUndefined();
    expect(result.donut).toBe(false);
    expect(result.shareSum).toBe(4.5);
  });

  it('leaves cash split by asset without a link and a part worth nothing at the end without a row', () => {
    const result = breakdown(
      item([
        { key: 'Currency-CZK', kind: 'Currency', symbol: 'CZK', name: 'Česká koruna', value: 1000 },
        { key: 'Crypto-ADA', kind: 'Crypto', symbol: 'ADA', name: 'Cardano', value: 0.2 },
      ]),
      context('asset'),
    );

    expect(result.rows.map((row) => [row.name, row.link])).toEqual([['Česká koruna (CZK)', undefined]]);
  });

  it('opens an account on Přehled with its portfolios checked', () => {
    const [row] = breakdown(
      item([{ key: 'a', platform: 'Portu', account: 'Klasický', portfolioIds: ['p1', 'p2'], value: 1000 }]),
      context('account'),
    ).rows;

    expect([row.name, row.detail]).toEqual(['Klasický', 'Portu · 2 portfolia']);
    expect(row.link).toEqual({ commands: ['/'], queryParams: { mode: 'portfolios', portfolios: 'p1,p2' } });
  });
});
