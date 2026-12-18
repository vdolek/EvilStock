import type { IncomeMonthItem } from '../../api/generated/model';
import { incomeYears, yearLabel } from './years';

function month(from: string, to: string, net: number, forecast = false): IncomeMonthItem {
  return { from, to, forecast, dividends: net, interest: 0, staking: 0, withheldTax: forecast ? null : 1 };
}

/** The months of a year, the first and the last of them cut to the days given. */
function months(year: number, first: number, last: number, net: number, forecast = false): IncomeMonthItem[] {
  return Array.from({ length: last - first + 1 }, (_, index) => {
    const number = String(first + index).padStart(2, '0');
    const days = new Date(Date.UTC(year, first + index, 0)).getUTCDate();
    return month(`${String(year)}-${number}-01`, `${String(year)}-${number}-${String(days)}`, net, forecast);
  });
}

describe('incomeYears', () => {
  it('sums the months of each year apart from the forecast', () => {
    const [year] = incomeYears([...months(2026, 1, 6, 10), ...months(2026, 7, 12, 5, true)]);

    expect(year.actual?.dividends).toBe(60);
    expect(year.forecast?.dividends).toBe(30);
    expect(year.total).toBe(90);
    expect(year.withheldTax).toBe(6);
    expect(year.to).toBe('2026-06-30');
  });

  it('compares the running year with its forecast against the year before', () => {
    const years = incomeYears([
      ...months(2025, 1, 12, 10),
      ...months(2026, 1, 6, 10),
      ...months(2026, 7, 12, 15, true),
    ]);

    expect(years[1].change).toBeCloseTo(0.25);
  });

  it('compares the running month counted whole, not a December the range cuts in the past', () => {
    const december = month('2026-12-01', '2026-12-18', 10);
    const cut = [...months(2025, 1, 12, 10), ...months(2026, 1, 11, 10), december];

    expect(incomeYears([...cut, ...months(2027, 1, 12, 10, true)])[1].change).toBe(0);
    expect(incomeYears(cut)[1].change).toBeUndefined();
  });

  it('does not compare a year cut at its start nor one the forecast does not finish', () => {
    const years = incomeYears([
      month('2024-03-15', '2024-03-31', 10),
      ...months(2024, 4, 12, 10),
      ...months(2025, 1, 12, 10),
      ...months(2026, 1, 12, 10, true),
      ...months(2027, 1, 6, 10, true),
    ]);

    expect(years.map((year) => year.change)).toEqual([undefined, undefined, 0, undefined]);
  });
});

describe('yearLabel', () => {
  it('names a cut year by its days and a year of the forecast alone', () => {
    const years = incomeYears([
      month('2024-03-15', '2024-03-31', 10),
      ...months(2024, 4, 12, 10),
      ...months(2025, 1, 12, 10),
      month('2026-01-01', '2026-01-18', 10),
      ...months(2026, 2, 12, 10, true),
      ...months(2027, 1, 1, 10, true),
    ]);

    expect(years.map(yearLabel)).toEqual(['2024\n(od 15. 3.)', '2025', '2026\n(do 18. 1.)', '2027\nodhad']);
  });
});
