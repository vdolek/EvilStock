import { Directive, ElementRef, inject, input, output } from '@angular/core';

/** Reports a click that both starts and ends on the backdrop of a modal `dialog`. */
@Directive({
  selector: 'dialog[appBackdropClose]',
  host: {
    '(pointerdown)': 'pressed($event)',
    '(click)': 'clicked($event)',
  },
})
export class BackdropClose {
  readonly backdropEnabled = input(true);
  readonly backdropClosed = output();

  private readonly host = inject<ElementRef<HTMLDialogElement>>(ElementRef).nativeElement;
  private pressedOutside = false;

  protected pressed(event: PointerEvent): void {
    this.pressedOutside = this.isOutside(event);
  }

  protected clicked(event: MouseEvent): void {
    if (this.backdropEnabled() && this.pressedOutside && this.isOutside(event)) this.backdropClosed.emit();
  }

  private isOutside(event: MouseEvent): boolean {
    const { left, right, top, bottom } = this.host.getBoundingClientRect();
    return event.clientX < left || event.clientX > right || event.clientY < top || event.clientY > bottom;
  }
}
