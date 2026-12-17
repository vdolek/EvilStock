/** Where the day's popup goes: its top left corner, the side of the day's line it is on, and its arrow's height. */
export interface TooltipPlace {
  x: number;
  y: number;
  side: 'left' | 'right';
  arrowY: number;
}

/**
 * Puts a popup of `width` × `height` beside the day's line at `lineX`, `gap` away: on its right where it fits or
 * where the line is in the left half, else on its left. It is centred on the pointer's height and kept inside the
 * chart; its arrow points at the pointer's height and stays `gap` from the popup's corners.
 */
export function placeTooltip(
  lineX: number,
  pointerY: number,
  [width, height]: readonly [number, number],
  [viewWidth, viewHeight]: readonly [number, number],
  gap: number,
): TooltipPlace {
  const right = lineX + gap + width <= viewWidth || lineX < viewWidth / 2;
  const y = Math.min(Math.max(pointerY - height / 2, 0), Math.max(viewHeight - height, 0));
  return {
    x: right ? lineX + gap : lineX - gap - width,
    y,
    side: right ? 'right' : 'left',
    arrowY: Math.min(Math.max(pointerY - y, gap), height - gap),
  };
}
