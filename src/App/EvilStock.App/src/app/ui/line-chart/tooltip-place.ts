/** Where the day's popup goes: its top left corner, its side of the point it shows, and its arrow's position. */
export interface TooltipPlace {
  x: number;
  y: number;
  side: 'left' | 'right' | 'top' | 'bottom';
  /** Along the popup's side that faces the point. */
  arrow: number;
}

const clamp = (value: number, min: number, max: number) => Math.min(Math.max(value, min), Math.max(max, min));

/**
 * Puts a popup of `width` × `height` beside the day's line at `lineX`, `gap` away and centred on the pointer's
 * height: on its right where it fits, else on its left. Where neither fits, it goes above the pointer, or below where
 * that does not fit either. It stays inside the chart; its arrow points at the line at the pointer's height and stays
 * `gap` from the popup's corners.
 */
export function placeTooltip(
  lineX: number,
  pointerY: number,
  [width, height]: readonly [number, number],
  [viewWidth, viewHeight]: readonly [number, number],
  gap: number,
): TooltipPlace {
  const right = lineX + gap + width <= viewWidth;
  const left = lineX - gap - width >= 0;
  if (right || left) {
    const y = clamp(pointerY - height / 2, 0, viewHeight - height);
    return {
      x: right ? lineX + gap : lineX - gap - width,
      y,
      side: right ? 'right' : 'left',
      arrow: clamp(pointerY - y, gap, height - gap),
    };
  }
  const x = clamp(lineX - width / 2, 0, viewWidth - width);
  const above = pointerY - gap - height >= 0;
  return {
    x,
    y: above ? pointerY - gap - height : Math.min(pointerY + gap, Math.max(viewHeight - height, 0)),
    side: above ? 'top' : 'bottom',
    arrow: clamp(lineX - x, gap, width - gap),
  };
}
