import type { AllocationItem } from '../../api/generated/model';
import { effectLines, effectRows } from './effect';
import type { PartRow } from './parts';

const row = (key: string, value: number, tone: string): PartRow => ({
  key,
  name: key,
  detail: '',
  value,
  share: 0,
  tone,
});

describe('effectRows', () => {
  it('lists the foreign currencies in the order of the parts, then the koruna and the coins', () => {
    const item: AllocationItem = {
      from: '2026-01-01',
      to: '2026-12-16',
      total: 1000,
      parts: [],
      days: [],
      totals: [],
      assetsWithoutPrice: [],
      currencyEffect: {
        profit: 60,
        price: 50,
        income: 20,
        fx: -10,
        fxDays: [],
        parts: [
          { key: 'Crypto', assetCount: 1, cash: 0, profit: 30, price: 30, income: 0 },
          { key: 'CZK', assetCount: 1, cash: 0, profit: 10, price: 0, income: 10 },
          { key: 'EUR', assetCount: 1, cash: 0, rateFrom: 25, rateTo: 24, profit: 20, price: 20, income: 10, fx: -10 },
        ],
      },
    };

    const rows = effectRows(item, [row('Crypto', 500, 'part-3'), row('CZK', 300, 'part-1'), row('EUR', 200, 'part-2')]);

    expect(rows.map((effect) => [effect.name, effect.value, effect.change, effect.fx])).toEqual([
      ['EUR', 200, 24 / 25 - 1, -10],
      ['CZK', 300, undefined, undefined],
      ['Krypto', 500, undefined, undefined],
    ]);
  });
});

describe('effectLines', () => {
  const item = (fxDays: number[] | null): AllocationItem => ({
    from: '2026-01-01',
    to: '2026-01-02',
    total: 0,
    parts: [],
    days: ['2026-01-01', '2026-01-02'],
    totals: [],
    assetsWithoutPrice: [],
    currencyEffect: {
      profit: 0,
      price: 0,
      income: 0,
      fx: -5,
      fxDays: [0, -5],
      parts: [
        { key: 'CZK', assetCount: 1, cash: 0, profit: 0, price: 0, income: 0 },
        { key: 'USD', assetCount: 1, cash: 0, profit: 0, price: 0, income: 0, fx: -5, fxDays },
      ],
    },
  });
  const parts = [row('CZK', 1, 'part-1'), row('USD', 1, 'part-4')];

  it('draws Celkem and each foreign currency with its days', () => {
    const source = item([0, -5]);
    expect(effectLines(source, effectRows(source, parts))).toEqual([
      { name: 'Celkem', tone: 'part-total', values: [0, -5] },
      { name: 'USD', tone: 'part-4', values: [0, -5] },
    ]);
  });

  it('draws nothing without a foreign currency', () => {
    const source = item(null);
    expect(effectLines(source, effectRows(source, parts))).toEqual([]);
  });
});
