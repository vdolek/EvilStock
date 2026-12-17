import { placeTooltip } from './tooltip-place';

describe('placeTooltip', () => {
  const size = [100, 60] as const;
  const view = [400, 200] as const;

  it('puts the popup right of the line, centred on the pointer', () => {
    expect(placeTooltip(120, 90, size, view, 12)).toEqual({ x: 132, y: 60, side: 'right', arrowY: 30 });
  });

  it('puts the popup left of a line near the right edge', () => {
    expect(placeTooltip(320, 90, size, view, 12)).toEqual({ x: 208, y: 60, side: 'left', arrowY: 30 });
  });

  it('keeps the popup inside the chart and its arrow at the pointer, clear of the corners', () => {
    expect(placeTooltip(120, 5, size, view, 12)).toEqual({ x: 132, y: 0, side: 'right', arrowY: 12 });
    expect(placeTooltip(120, 190, size, view, 12)).toEqual({ x: 132, y: 140, side: 'right', arrowY: 48 });
  });
});
