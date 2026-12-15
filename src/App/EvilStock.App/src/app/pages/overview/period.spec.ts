import { daysBetween, isDay, periodRange, pragueDay, yearBefore } from './period';

describe('periodRange', () => {
  it('starts at the first transaction from the start', () => {
    expect(periodRange('start', '2026-12-08', '')).toEqual({ to: '2026-12-08' });
  });

  it('starts this year on the first of January of the end day', () => {
    expect(periodRange('year', '2025-03-04', '')).toEqual({ from: '2025-01-01', to: '2025-03-04' });
  });

  it('starts twelve months a year before the end day', () => {
    expect(periodRange('months12', '2026-12-08', '')).toEqual({ from: '2025-12-08', to: '2026-12-08' });
  });

  it('starts twelve months no earlier than the first day the API takes', () => {
    expect(periodRange('months12', '2000-06-01', '')).toEqual({ from: '2000-01-01', to: '2000-06-01' });
  });

  it('starts three months ninety days before the end day', () => {
    expect(periodRange('months3', '2026-12-08', '')).toEqual({ from: '2026-09-09', to: '2026-12-08' });
  });

  it('starts a month thirty days before the end day', () => {
    expect(periodRange('month', '2026-03-10', '')).toEqual({ from: '2026-02-08', to: '2026-03-10' });
  });

  it('starts a custom period on its own day', () => {
    expect(periodRange('custom', '2026-12-08', '2026-06-01')).toEqual({ from: '2026-06-01', to: '2026-12-08' });
  });
});

describe('yearBefore', () => {
  it('moves a leap day to the last day of February', () => {
    expect(yearBefore('2024-02-29')).toBe('2023-02-28');
  });
});

describe('daysBetween', () => {
  it('counts whole days across a change of time', () => {
    expect(daysBetween('2026-03-20', '2026-04-03')).toBe(14);
  });
});

describe('pragueDay', () => {
  it('is the day in Prague, not in the browser', () => {
    expect(pragueDay(new Date('2026-12-08T23:30:00Z'))).toBe('2026-12-09');
  });
});

describe('isDay', () => {
  it('takes a real day and rejects a day that does not exist or another form', () => {
    expect(isDay('2024-02-29')).toBe(true);
    expect(isDay('2025-02-29')).toBe(false);
    expect(isDay('2025-99-99')).toBe(false);
    expect(isDay('2025-1-1')).toBe(false);
  });
});
