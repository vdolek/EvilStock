import { arrow, autoUpdate, computePosition, flip, offset, shift } from '@floating-ui/dom';

/** A tooltip popup with its arrow, appended to the body and hidden. The styles are in `src/styles/tooltip.css`. */
export function createTooltipLayer(document: Document): { tip: HTMLElement; pointer: HTMLElement } {
  const tip = document.createElement('div');
  tip.className = 'tooltip';
  tip.setAttribute('role', 'tooltip');
  tip.hidden = true;
  const pointer = document.createElement('span');
  pointer.className = 'tooltip-arrow';
  pointer.setAttribute('aria-hidden', 'true');
  document.body.append(tip);
  return { tip, pointer };
}

/** Keeps `tip` above `anchor`, or on the side with room, with `pointer` towards it; returns the stop. */
export function placeTooltip(anchor: HTMLElement, tip: HTMLElement, pointer: HTMLElement): () => void {
  return autoUpdate(anchor, tip, () => {
    void computePosition(anchor, tip, {
      strategy: 'fixed',
      placement: 'top',
      middleware: [offset(10), flip(), shift({ padding: 8 }), arrow({ element: pointer, padding: 8 })],
    }).then(({ x, y, placement, middlewareData }) => {
      // Whole device pixels keep the border sharp where the arrow meets it.
      const ratio = tip.ownerDocument.defaultView?.devicePixelRatio ?? 1;
      tip.style.setProperty('--tooltip-x', `${String(Math.round(x * ratio) / ratio)}px`);
      tip.style.setProperty('--tooltip-y', `${String(Math.round(y * ratio) / ratio)}px`);
      tip.dataset['tooltipSide'] = placement.split('-')[0];
      // The middleware gives the start of the arrow's box, unturned; the styles place its centre.
      const { x: arrowX, y: arrowY } = middlewareData.arrow ?? {};
      if (arrowX !== undefined) tip.style.setProperty('--arrow-x', `${String(arrowX + pointer.offsetWidth / 2)}px`);
      if (arrowY !== undefined) tip.style.setProperty('--arrow-y', `${String(arrowY + pointer.offsetHeight / 2)}px`);
    });
  });
}
