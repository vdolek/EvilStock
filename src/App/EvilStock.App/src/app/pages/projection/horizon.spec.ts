import { horizonRange } from './horizon';

describe('horizonRange', () => {
  it('ends a preset on the last day of the month the years after today and starts it at the first transaction', () => {
    expect(horizonRange('10', '2026-12-17', '2024-01-01', '2030-06-30')).toEqual({ to: '2036-12-31' });
    expect(horizonRange('5', '2026-02-28', '2024-01-01', '2030-06-30')).toEqual({ to: '2031-02-28' });
    expect(horizonRange('20', '2028-02-29', '2024-01-01', '2030-06-30')).toEqual({ to: '2048-02-29' });
  });

  it('runs a custom range between its days, from the first transaction to the end of +10 let without them', () => {
    expect(horizonRange('custom', '2026-12-17', '2024-01-01', '2030-06-30')).toEqual({
      from: '2024-01-01',
      to: '2030-06-30',
    });
    expect(horizonRange('custom', '2026-12-17', undefined, undefined)).toEqual({ to: '2036-12-31' });
  });

  it('keeps a custom start that is not a day for the range check', () => {
    expect(horizonRange('custom', '2026-12-17', '', '2030-06-30')).toEqual({ from: '', to: '2030-06-30' });
  });
});
