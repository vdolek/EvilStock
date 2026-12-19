import { Directive, ElementRef, inject, input, output } from '@angular/core';

/** A drag past a quarter of the height closes, and so does a flick of this many pixels per millisecond and this far. */
const flickSpeed = 0.5;

const flickDistance = 24;

/**
 * Lets a bottom sheet be dragged down by its grip or header and closes it when let go far or fast enough. Works only
 * where the `.sheet-grip` inside shows, which is on a phone.
 */
@Directive({
  selector: '[appDragClose]',
  host: {
    '(pointerdown)': 'start($event)',
    '(pointermove)': 'move($event)',
    '(pointerup)': 'end($event)',
    '(pointercancel)': 'reset()',
  },
})
export class DragClose {
  /** Off while the sheet must stay open. */
  readonly dragEnabled = input(true);
  readonly dragClosed = output();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private from: { y: number; time: number; pointer: number } | null = null;
  private offset = 0;

  protected start(event: PointerEvent): void {
    if (!this.dragEnabled() || event.button !== 0 || !(event.target instanceof Element)) return;
    if (!event.target.closest('.sheet-grip, header') || event.target.closest('button, a, input, select, textarea'))
      return;
    const grip = this.host.querySelector('.sheet-grip');
    if (!grip || getComputedStyle(grip).display === 'none') return;

    this.from = { y: event.clientY, time: event.timeStamp, pointer: event.pointerId };
    this.offset = 0;
    this.host.classList.add('dragging');
    this.host.setPointerCapture(event.pointerId);
  }

  protected move(event: PointerEvent): void {
    if (!this.from) return;
    this.offset = Math.max(0, event.clientY - this.from.y);
    this.host.style.translate = `0 ${String(this.offset)}px`;
  }

  protected end(event: PointerEvent): void {
    if (!this.from) return;
    const elapsed = Math.max(1, event.timeStamp - this.from.time);
    const closes =
      this.offset > this.host.offsetHeight / 4 || (this.offset > flickDistance && this.offset / elapsed > flickSpeed);
    this.reset();
    if (closes) this.dragClosed.emit();
  }

  protected reset(): void {
    if (this.from) this.host.releasePointerCapture(this.from.pointer);
    this.from = null;
    this.offset = 0;
    this.host.classList.remove('dragging');
    this.host.style.translate = '';
  }
}
