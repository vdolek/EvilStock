import { DOCUMENT, DestroyRef, Directive, ElementRef, afterRenderEffect, inject, input, signal } from '@angular/core';
import { arrow, autoUpdate, computePosition, flip, offset, shift } from '@floating-ui/dom';

let nextTooltipId = 0;

/**
 * A short explanation of its element with an arrow towards it: shows on hover, focus and a press, closes on leaving,
 * Esc or a press elsewhere. The element names it as its description. The styles are in `src/styles/tooltip.css`.
 */
@Directive({
  selector: '[appTooltip]',
  host: {
    '[attr.aria-describedby]': 'id',
    '(mouseenter)': 'open.set(true)',
    '(mouseleave)': 'leave()',
    '(focus)': 'open.set(true)',
    '(blur)': 'open.set(false)',
    '(click)': 'open.set(true)',
    '(document:keydown.escape)': 'open.set(false)',
    '(document:pointerdown)': 'closeOutside($event)',
  },
})
export class Tooltip {
  readonly text = input.required<string>({ alias: 'appTooltip' });
  readonly tooltipHeading = input<string>();

  protected readonly id = `tooltip-${String(nextTooltipId++)}`;
  protected readonly open = signal(false);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  constructor() {
    const document = inject(DOCUMENT);
    const tip = document.createElement('div');
    tip.id = this.id;
    tip.className = 'tooltip';
    tip.setAttribute('role', 'tooltip');
    tip.hidden = true;
    const pointer = document.createElement('span');
    pointer.className = 'tooltip-arrow';
    pointer.setAttribute('aria-hidden', 'true');
    document.body.append(tip);
    inject(DestroyRef).onDestroy(() => {
      tip.remove();
    });

    afterRenderEffect((onCleanup) => {
      const heading = this.tooltipHeading();
      tip.replaceChildren(
        ...(heading ? [Object.assign(document.createElement('strong'), { textContent: heading })] : []),
        Object.assign(document.createElement('span'), { textContent: this.text() }),
        pointer,
      );
      tip.hidden = !this.open();
      if (!this.open()) return;
      const stop = autoUpdate(this.host, tip, () => {
        void computePosition(this.host, tip, {
          strategy: 'fixed',
          placement: 'top',
          middleware: [offset(10), flip(), shift({ padding: 8 }), arrow({ element: pointer, padding: 8 })],
        }).then(({ x, y, placement, middlewareData }) => {
          // Whole device pixels keep the border sharp where the arrow meets it.
          const ratio = document.defaultView?.devicePixelRatio ?? 1;
          tip.style.setProperty('--tooltip-x', `${String(Math.round(x * ratio) / ratio)}px`);
          tip.style.setProperty('--tooltip-y', `${String(Math.round(y * ratio) / ratio)}px`);
          tip.dataset['tooltipSide'] = placement.split('-')[0];
          // The middleware gives the start of the arrow's box, unturned; the styles place its centre.
          const { x: arrowX, y: arrowY } = middlewareData.arrow ?? {};
          if (arrowX !== undefined) tip.style.setProperty('--arrow-x', `${String(arrowX + pointer.offsetWidth / 2)}px`);
          if (arrowY !== undefined)
            tip.style.setProperty('--arrow-y', `${String(arrowY + pointer.offsetHeight / 2)}px`);
        });
      });
      onCleanup(stop);
    });
  }

  protected leave(): void {
    if (this.host.ownerDocument.activeElement !== this.host) this.open.set(false);
  }

  protected closeOutside(event: PointerEvent): void {
    if (event.target instanceof Node && !this.host.contains(event.target)) this.open.set(false);
  }
}
