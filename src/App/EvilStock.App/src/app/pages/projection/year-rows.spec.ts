import type { ProjectionMonthItem } from '../../api/generated/model';
import { yearRows } from './year-rows';

function month(day: string): ProjectionMonthItem {
  const scenario = { value: 0, profit: 0 };
  return {
    day,
    deposit: 0,
    invested: 0,
    pessimistic: scenario,
    realistic: scenario,
    optimistic: scenario,
    lossProbability: 0,
  };
}

const days = (months: readonly ProjectionMonthItem[]) => months.map((item) => item.day);

describe('yearRows', () => {
  it('takes the end of each year and the last day of the range', () => {
    const months = ['2026-12-31', '2027-01-31', '2027-11-30', '2027-12-31', '2028-01-31', '2028-02-15'].map(month);

    expect(days(yearRows(months))).toEqual(['2026-12-31', '2027-12-31', '2028-02-15']);
  });

  it('takes a last day at the end of a year once', () => {
    expect(days(yearRows(['2027-11-30', '2027-12-31'].map(month)))).toEqual(['2027-12-31']);
  });
});
