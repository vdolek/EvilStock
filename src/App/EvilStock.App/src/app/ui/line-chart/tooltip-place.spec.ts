import { placeTooltip } from './tooltip-place';

describe('placeTooltip', () => {
  const size = [100, 60] as const;
  const view = [400, 200] as const;

  it('puts the popup right of the line, centred on the pointer', () => {
    expect(placeTooltip(120, 90, size, view, 12)).toEqual({ x: 132, y: 60, side: 'right', arrow: 30 });
  });

  it('puts the popup left of a line near the right edge', () => {
    expect(placeTooltip(320, 90, size, view, 12)).toEqual({ x: 208, y: 60, side: 'left', arrow: 30 });
  });

  it('keeps the popup inside the chart and its arrow at the pointer, clear of the corners', () => {
    expect(placeTooltip(120, 5, size, view, 12)).toEqual({ x: 132, y: 0, side: 'right', arrow: 12 });
    expect(placeTooltip(120, 190, size, view, 12)).toEqual({ x: 132, y: 140, side: 'right', arrow: 48 });
  });

  it('puts the popup above the pointer where neither side of the line fits, below where above does not', () => {
    const narrow = [180, 200] as const;
    expect(placeTooltip(90, 120, size, narrow, 12)).toEqual({ x: 40, y: 48, side: 'top', arrow: 50 });
    expect(placeTooltip(90, 40, size, narrow, 12)).toEqual({ x: 40, y: 52, side: 'bottom', arrow: 50 });
  });
});
