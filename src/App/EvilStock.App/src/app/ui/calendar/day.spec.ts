import { addMonths, clampDay, monthsBetween, pageAfterFocus, pragueDay, realDay } from './day';

describe('pragueDay', () => {
  it('is the day in Prague, not in the browser', () => {
    expect(pragueDay(new Date('2026-12-08T23:30:00Z'))).toBe('2026-12-09');
  });
});

describe('addMonths', () => {
  it('moves by months and years across the turn of a year', () => {
    expect(addMonths('2026-12-08', 1)).toBe('2027-01-08');
    expect(addMonths('2026-01-08', -1)).toBe('2025-12-08');
    expect(addMonths('2026-12-08', -12)).toBe('2025-12-08');
  });

  it('takes the last day of a shorter month', () => {
    expect(addMonths('2026-03-31', -1)).toBe('2026-02-28');
    expect(addMonths('2023-02-29', 12)).toBe('2024-02-29');
    expect(addMonths('2024-02-29', 12)).toBe('2025-02-28');
  });
});

describe('clampDay', () => {
  it('keeps a day inside the limits that are set', () => {
    expect(clampDay('1999-05-01', '2000-01-01', undefined)).toBe('2000-01-01');
    expect(clampDay('2027-01-01', undefined, '2026-12-15')).toBe('2026-12-15');
    expect(clampDay('2026-06-01', '2000-01-01', '2026-12-15')).toBe('2026-06-01');
  });
});

describe('realDay', () => {
  it('keeps a real day and refuses one the calendar does not have', () => {
    expect(realDay('2024-02-29')).toBe('2024-02-29');
    expect(realDay('2026-02-30')).toBeUndefined();
    expect(realDay('2020-13-45')).toBeUndefined();
    expect(realDay('9. 12. 2026')).toBeUndefined();
  });
});

describe('monthsBetween', () => {
  it('counts months across years whatever the days', () => {
    expect(monthsBetween('2025-11-30', '2026-02-01')).toBe(3);
    expect(monthsBetween('2026-02-01', '2025-11-30')).toBe(-3);
  });
});

describe('pageAfterFocus', () => {
  it('keeps the page while the day is in either month', () => {
    expect(pageAfterFocus('2026-11-01', '2026-11-30', 2)).toBe('2026-11-01');
    expect(pageAfterFocus('2026-11-01', '2026-12-31', 2)).toBe('2026-11-01');
  });

  it('moves by one month to a day just beyond either month', () => {
    expect(pageAfterFocus('2026-11-01', '2026-10-31', 2)).toBe('2026-10-01');
    expect(pageAfterFocus('2026-11-01', '2027-01-01', 2)).toBe('2026-12-01');
  });

  it('moves by whole pairs of months to a farther day', () => {
    expect(pageAfterFocus('2026-11-01', '2027-12-05', 2)).toBe('2027-11-01');
    expect(pageAfterFocus('2026-11-01', '2025-11-05', 2)).toBe('2025-11-01');
  });

  it('follows the day with one month shown', () => {
    expect(pageAfterFocus('2026-11-01', '2026-12-01', 1)).toBe('2026-12-01');
    expect(pageAfterFocus('2026-11-01', '2027-03-05', 1)).toBe('2027-03-01');
  });
});
