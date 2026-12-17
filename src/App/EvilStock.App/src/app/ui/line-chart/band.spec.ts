import { bandHeights } from './band';

describe('bandHeights', () => {
  it('is the distance between the lines and leaves the days without a value empty', () => {
    expect(bandHeights({ lower: [null, 90, 80], upper: [null, 110, 130] })).toEqual([null, 20, 50]);
  });
});
