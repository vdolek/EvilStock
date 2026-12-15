import { dayRange } from './range';

describe('dayRange', () => {
  const days = ['2026-01-01', '2026-01-02', '2026-01-03', '2026-01-04'];

  it('orders a range dragged backwards', () => {
    expect(dayRange(days, 2.6, 0.4)).toEqual({ from: '2026-01-01', to: '2026-01-04' });
  });

  it('clamps indexes beyond the days', () => {
    expect(dayRange(days, -3, 9)).toEqual({ from: '2026-01-01', to: '2026-01-04' });
  });

  it('chooses nothing within one day', () => {
    expect(dayRange(days, 1.2, 0.8)).toBeUndefined();
  });
});
