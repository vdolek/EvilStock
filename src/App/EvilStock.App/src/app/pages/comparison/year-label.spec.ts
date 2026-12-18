import { yearLabel } from './year-label';

describe('yearLabel', () => {
  it('names where the period cuts the first and the last year', () => {
    expect(yearLabel({ year: 2022, from: '2022-03-01', to: '2022-12-31' })).toBe('2022 (od 3/2022)');
    expect(yearLabel({ year: 2024, from: '2024-01-01', to: '2024-12-31' })).toBe('2024');
    expect(yearLabel({ year: 2026, from: '2026-01-01', to: '2026-12-17' })).toBe('2026 (do 17. 12.)');
  });
});
