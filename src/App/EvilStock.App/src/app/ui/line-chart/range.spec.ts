import { RangeDrag, dayRange } from './range';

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

describe('RangeDrag', () => {
  const days = ['2026-01-01', '2026-01-02', '2026-01-03', '2026-01-04'];

  it('ends in the range between where it began and where the pointer was last', () => {
    const drag = new RangeDrag();
    drag.begin(0.2);
    drag.follow(2.1);

    expect(drag.finish(days, undefined)).toEqual({ from: '2026-01-01', to: '2026-01-03' });
    expect(drag.span).toBeUndefined();
  });

  it('chooses nothing once cancelled, even when the mouse is released over other days', () => {
    const drag = new RangeDrag();
    drag.begin(0);
    drag.follow(3);
    drag.cancel();
    drag.follow(2);

    expect(drag.span).toBeUndefined();
    expect(drag.finish(days, 3)).toBeUndefined();
  });
});
