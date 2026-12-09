import { parseDay } from './date-input';

describe('parseDay', () => {
  it('reads a Czech day with or without spaces', () => {
    expect(parseDay('9. 12. 2026')).toBe('2026-12-09');
    expect(parseDay(' 1.2.2025 ')).toBe('2025-02-01');
  });

  it('reads a day separated by commas or spaces, as a phone keypad types it', () => {
    expect(parseDay('9,12,2026')).toBe('2026-12-09');
    expect(parseDay('9 12 2026')).toBe('2026-12-09');
  });

  it('refuses a day the calendar does not have', () => {
    expect(parseDay('29. 2. 2025')).toBeUndefined();
    expect(parseDay('31. 4. 2026')).toBeUndefined();
  });

  it('refuses text that is not a day', () => {
    expect(parseDay('2026-12-09')).toBeUndefined();
    expect(parseDay('')).toBeUndefined();
  });
});
