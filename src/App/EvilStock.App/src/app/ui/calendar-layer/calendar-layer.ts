import { Component, ElementRef, afterRenderEffect, input, model, viewChild } from '@angular/core';
import { autoUpdate, computePosition, flip, offset, shift, size } from '@floating-ui/dom';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';

/**
 * The layer of a field's calendar: while `open`, the projected calendar floats under `anchor` on a desktop and rises
 * from the bottom edge under `label` on a phone. Escape, a press outside it and `anchor`, and focus leaving them close
 * it; focus returns to `opener` unless it went to another control.
 */
@Component({
  selector: 'app-calendar-layer',
  imports: [Button, Icon],
  templateUrl: './calendar-layer.html',
  styleUrl: './calendar-layer.css',
  host: {
    '(document:pointerdown)': 'closeOutside($event)',
    '(document:keydown.escape)': 'escape($event)',
    '(document:focusin)': 'closeOutside($event)',
  },
})
export class CalendarLayer {
  readonly anchor = input.required<HTMLElement>();
  readonly opener = input.required<HTMLElement>();
  readonly label = input.required<string>();
  readonly panelId = input.required<string>();
  readonly open = model(false);

  private readonly layer = viewChild.required<ElementRef<HTMLElement>>('layer');
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');

  /** The input clicked into keeps the focus for typing. */
  private fromInput = false;

  constructor() {
    // The calendar lies in the top layer, above a modal dialog and out of its overflow, so the page does not move.
    afterRenderEffect((onCleanup) => {
      const panel = this.panel()?.nativeElement;
      if (!panel) return;
      const anchor = this.anchor();
      const opener = this.opener();
      const layer = this.layer().nativeElement;
      layer.showPopover();
      if (!this.fromInput) panel.focus();
      // The layer is the element that floats; the panel inside it scrolls when the viewport is too short.
      const stop = autoUpdate(anchor, layer, () => {
        void computePosition(anchor, layer, {
          strategy: 'fixed',
          placement: 'bottom-start',
          middleware: [
            offset(6),
            flip(),
            shift({ padding: 8, crossAxis: true }),
            size({
              padding: 8,
              apply: ({ availableHeight }) => {
                layer.style.setProperty('--calendar-available-height', `${String(availableHeight)}px`);
              },
            }),
          ],
        }).then(({ x, y }) => {
          layer.style.setProperty('--calendar-x', `${String(x)}px`);
          layer.style.setProperty('--calendar-y', `${String(y)}px`);
        });
      });
      onCleanup(() => {
        stop();
        layer.hidePopover();
        // A chosen day leaves with the calendar and takes the focus to the body; a click on another control keeps it.
        const active = layer.ownerDocument.activeElement;
        if (!active || active === layer.ownerDocument.body || layer.contains(active)) opener.focus();
      });
    });
  }

  /** The opener toggles the layer here, so that its state is current before the parent renders again. */
  toggle(): void {
    this.fromInput = false;
    this.open.set(!this.open());
  }

  /** A click into the input opens the calendar beside it; the sheet of a phone would cover the input and its keyboard. */
  openFromInput(): void {
    const sheet = getComputedStyle(this.layer().nativeElement).getPropertyValue('--calendar-sheet').trim() === '1';
    if (sheet || this.open()) return;
    this.fromInput = true;
    this.open.set(true);
  }

  /** Escape closes the calendar alone, not a dialog around the field. */
  protected escape(event: Event): void {
    if (!this.open()) return;
    event.preventDefault();
    event.stopPropagation();
    this.open.set(false);
  }

  /** A press or focus outside the calendar and its field closes it, so Tab never reaches the controls behind it. */
  protected closeOutside(event: Event): void {
    const target = event.target;
    if (!this.open() || !(target instanceof Node) || this.panel()?.nativeElement.contains(target)) return;
    // The layer, the backdrop of a phone, lies inside the anchor and is not a part of the field.
    const inField = this.anchor().contains(target) && !this.layer().nativeElement.contains(target);
    if (!inField) this.open.set(false);
  }
}
