import { DOCUMENT, DestroyRef, Directive, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationStart, Router } from '@angular/router';
import { createTooltipLayer, placeTooltip } from './tooltip-layer';

/** The element cut off with an ellipsis that holds `target`, when its text does not fit. */
function truncatedTextOf(target: EventTarget | null): HTMLElement | undefined {
  if (!(target instanceof Node)) return undefined;
  const document = target.ownerDocument;
  const window = document?.defaultView;
  if (!document || !window) return undefined;
  for (let node: Node | null = target; node && node !== document.body; node = node.parentNode) {
    if (!(node instanceof window.HTMLElement)) continue;
    if (window.getComputedStyle(node).textOverflow !== 'ellipsis') continue;
    return overflows(node) ? node : undefined;
  }
  return undefined;
}

function overflows(element: HTMLElement): boolean {
  if (element.scrollWidth > element.clientWidth) return true;
  // The scroll width is whole pixels; a text wider by a fraction of a pixel still ends in an ellipsis.
  const style = element.ownerDocument.defaultView?.getComputedStyle(element);
  if (!style) return false;
  const range = element.ownerDocument.createRange();
  range.selectNodeContents(element);
  const sides = [style.paddingLeft, style.paddingRight, style.borderLeftWidth, style.borderRightWidth];
  const content = sides.reduce(
    (width, side) => width - (Number.parseFloat(side) || 0),
    element.getBoundingClientRect().width,
  );
  return range.getBoundingClientRect().width > content + 0.1;
}

/**
 * Shows the whole text of any element cut off with an ellipsis in a tooltip: on hover, focus and a press; it closes on
 * leaving, Esc or a press elsewhere. Screen readers read the whole text already, so the tooltip is hidden from them.
 */
@Directive({
  selector: '[appTruncatedText]',
  host: {
    '(document:mouseover)': 'show($event.target)',
    '(document:focusin)': 'show($event.target)',
    '(document:pointerdown)': 'show($event.target)',
    '(document:mouseout)': 'leave($event)',
    '(document:focusout)': 'blur($event.target)',
    '(document:keydown.escape)': 'hide()',
  },
})
export class TruncatedText {
  private readonly layer = createTooltipLayer(inject(DOCUMENT));
  private shown?: { element: HTMLElement; stop: () => void };

  constructor() {
    const { tip } = this.layer;
    tip.setAttribute('aria-hidden', 'true');
    // The top layer keeps it above a modal dialog.
    tip.popover = 'manual';
    // A press on a link leaves the page without a pointer leaving the text.
    inject(Router)
      .events.pipe(takeUntilDestroyed())
      .subscribe((event) => {
        if (event instanceof NavigationStart) this.hide();
      });
    inject(DestroyRef).onDestroy(() => {
      this.hide();
      tip.remove();
    });
  }

  protected show(target: EventTarget | null): void {
    const element = truncatedTextOf(target);
    if (element === this.shown?.element) return;
    this.hide();
    if (!element) return;
    const { tip, pointer } = this.layer;
    const text = element.textContent.replace(/\s+/g, ' ').trim();
    tip.replaceChildren(Object.assign(tip.ownerDocument.createElement('span'), { textContent: text }), pointer);
    tip.hidden = false;
    tip.showPopover();
    this.shown = { element, stop: placeTooltip(element, tip, pointer) };
  }

  protected leave(event: MouseEvent): void {
    const element = this.shown?.element;
    if (!element || (event.relatedTarget instanceof Node && element.contains(event.relatedTarget))) return;
    if (element.ownerDocument.activeElement && element.contains(element.ownerDocument.activeElement)) return;
    this.hide();
  }

  protected blur(target: EventTarget | null): void {
    if (target instanceof Node && this.shown?.element.contains(target)) this.hide();
  }

  protected hide(): void {
    if (!this.shown) return;
    this.shown.stop();
    this.shown = undefined;
    const { tip } = this.layer;
    tip.hidePopover();
    tip.hidden = true;
  }
}
