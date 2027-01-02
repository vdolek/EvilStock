import { byDay, drawnAtDay } from './time';

describe('drawnAtDay', () => {
  it('gives the drawn index under a day of a sampled axis, a fraction between two', () => {
    const days = [0, 7, 8, 14];

    expect([0, 3.5, 7, 8, 11, 14, 20, -2].map((day) => drawnAtDay(days, day))).toEqual([0, 0.5, 1, 2, 2.5, 3, 3, 0]);
  });
});

describe('byDay', () => {
  it('places each value of a sampled chart at its day, not at its order', () => {
    expect(byDay([0, 7, 8], [1, 2, 3])).toEqual([
      [0, 1],
      [7, 2],
      [8, 3],
    ]);
    expect(byDay(undefined, [1, 2])).toEqual([1, 2]);
  });
});
