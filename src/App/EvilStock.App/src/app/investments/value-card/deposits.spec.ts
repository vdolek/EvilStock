import { PortfolioNames } from '../names';
import { monthlyDeposits } from './deposits';

const krypto = '0193a000-0000-7000-8000-000000000301';
const names = new PortfolioNames([
  { id: 'a1', platform: 'Revolut', name: 'Krypto', portfolios: [{ id: krypto, name: 'DOT' }] },
]);

const inflow = (day: string, amount: number, fromKrypto = false) => ({
  day,
  portfolio: 'Akcie',
  account: 'Portu',
  sourcePortfolioId: fromKrypto ? krypto : null,
  sourcePortfolio: fromKrypto ? 'DOT' : null,
  sourceAccount: fromKrypto ? 'Krypto' : null,
  amount,
});

const outflow = (day: string, amount: number) => ({
  day,
  portfolioId: 'p1',
  portfolio: 'Akcie',
  account: 'Portu',
  amount,
});

describe('monthlyDeposits', () => {
  it('cuts the period into months, the first and the last partial', () => {
    const result = monthlyDeposits('2026-01-15', '2026-03-10', [], [], names);

    expect(result.months.map(({ from, to, partial }) => [from, to, partial])).toEqual([
      ['2026-01-15', '2026-01-31', true],
      ['2026-02-01', '2026-02-28', false],
      ['2026-03-01', '2026-03-10', true],
    ]);
  });

  it('sums each month with its transfers by source and averages by the months of the period', () => {
    const result = monthlyDeposits(
      '2025-12-01',
      '2026-02-14',
      [
        inflow('2025-12-03', 1000),
        inflow('2026-01-05', 500),
        inflow('2026-01-20', 300, true),
        inflow('2026-01-21', 200, true),
      ],
      [outflow('2026-02-14', 700)],
      names,
    );

    expect(result.months.map(({ deposits, withdrawals, transfers }) => [deposits, withdrawals, transfers])).toEqual([
      [1000, 0, []],
      [1000, 0, [{ label: 'Převod z Revolut · Krypto', amount: 500 }]],
      [0, 700, []],
    ]);
    expect([result.deposits, result.withdrawals]).toEqual([2000, 700]);
    expect(result.average).toBeCloseTo(2000 / 2.5);
  });

  it('crosses the end of a year', () => {
    const result = monthlyDeposits('2025-11-30', '2026-01-01', [], [], names);

    expect(result.months.map(({ from }) => from)).toEqual(['2025-11-30', '2025-12-01', '2026-01-01']);
  });
});
