import { DOCUMENT, DestroyRef, Directive, ElementRef, afterRenderEffect, inject, input, signal } from '@angular/core';
import { createTooltipLayer, placeTooltip } from './tooltip-layer';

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
  /** The text is an amount or a quantity: blurred in the private mode. */
  readonly tooltipPrivate = input(false);

  protected readonly id = `tooltip-${String(nextTooltipId++)}`;
  protected readonly open = signal(false);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  constructor() {
    const document = inject(DOCUMENT);
    const { tip, pointer } = createTooltipLayer(document);
    tip.id = this.id;
    inject(DestroyRef).onDestroy(() => {
      tip.remove();
    });

    afterRenderEffect((onCleanup) => {
      const heading = this.tooltipHeading();
      tip.replaceChildren(
        ...(heading ? [Object.assign(document.createElement('strong'), { textContent: heading })] : []),
        Object.assign(document.createElement('span'), {
          textContent: this.text(),
          className: this.tooltipPrivate() ? 'private-value' : '',
        }),
        pointer,
      );
      tip.hidden = !this.open();
      if (!this.open()) return;
      const stop = placeTooltip(this.host, tip, pointer);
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
