import { weekSample } from './weeks';

function daysFrom(first: string, count: number): string[] {
  const start = Date.parse(`${first}T00:00:00Z`);
  return Array.from({ length: count }, (_, index) => new Date(start + index * 86_400_000).toISOString().slice(0, 10));
}

describe('weekSample', () => {
  it('keeps a series of two years whole, also over a leap day', () => {
    expect(weekSample(daysFrom('2026-01-01', 731), [])).toBeUndefined();
    expect(weekSample(daysFrom('2023-12-18', 732), [])).toBeUndefined();
    expect(weekSample(daysFrom('2023-12-18', 733), [])).toBeDefined();
  });

  it('keeps a series of days that are not consecutive whole', () => {
    const months = Array.from({ length: 800 }, (_, index) => `${String(2006 + Math.floor(index / 12))}-01-31`);

    expect(weekSample(months, [])).toBeUndefined();
  });

  it('keeps the first and last day, each Sunday and the pinned days of a long daily series', () => {
    const days = daysFrom('2026-01-01', 740);

    const kept = weekSample(days, [11]) ?? [];

    expect(kept.slice(0, 4).map((index) => days[index])).toEqual([
      '2026-01-01',
      '2026-01-04',
      '2026-01-11',
      '2026-01-12',
    ]);
    expect(kept.at(-1)).toBe(739);
    expect(kept.length).toBe(109);
  });
});
