import { addMonths, clampDay, pragueDay } from './day';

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
