import { lastDayOf, monthRange, wholeMonths } from './months';

describe('lastDayOf', () => {
  it('is the last day of the month, in a leap year too', () => {
    expect(lastDayOf('2026-12-08')).toBe('2026-12-31');
    expect(lastDayOf('2024-02-01')).toBe('2024-02-29');
    expect(lastDayOf('2025-02-14')).toBe('2025-02-28');
  });
});

describe('monthRange', () => {
  it('runs from the first day of the first month to the last day of the last one', () => {
    expect(monthRange('2025-10-01', '2026-03-01')).toEqual({ from: '2025-10-01', to: '2026-03-31' });
    expect(monthRange('2026-03-01', '2025-10-01')).toEqual({ from: '2025-10-01', to: '2026-03-31' });
  });

  it('ends today in the current month and starts on the first day of data', () => {
    expect(monthRange('2021-01-01', '2026-12-01', '2021-01-04', '2026-12-15')).toEqual({
      from: '2021-01-04',
      to: '2026-12-15',
    });
  });
});

describe('wholeMonths', () => {
  it('holds for whole months and for months cut only by the limits', () => {
    expect(wholeMonths({ from: '2025-10-01', to: '2026-03-31' })).toBe(true);
    expect(wholeMonths({ from: '2021-01-04', to: '2026-12-15' }, '2021-01-04', '2026-12-15')).toBe(true);
  });

  it('fails for a range cut inside a month', () => {
    expect(wholeMonths({ from: '2026-11-03', to: '2026-11-30' })).toBe(false);
    expect(wholeMonths({ from: '2026-11-01', to: '2026-12-09' }, undefined, '2026-12-15')).toBe(false);
  });
});
