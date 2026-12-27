import { Component, ElementRef, effect, input, model, viewChild } from '@angular/core';
import { Button } from '../button/button';
import { DragClose } from '../sheet/drag-close';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';
import { BackdropClose } from './backdrop-close';

let nextDialogId = 0;

/**
 * A modal native `dialog` shown while `open`: an icon or a logo, a heading and `[dialogSubtitle]`, the content, and
 * `[dialogActions]` at the bottom, if any. Escape and the close button close it, except while `busy`.
 */
@Component({
  selector: 'app-dialog',
  imports: [BackdropClose, Button, DragClose, Icon],
  template: `
    <dialog
      #dialog
      appBackdropClose
      [backdropEnabled]="dismissible() && !busy()"
      (backdropClosed)="open.set(false)"
      appDragClose
      [dragEnabled]="!busy()"
      [attr.aria-labelledby]="headingId"
      [attr.aria-busy]="busy() || null"
      (cancel)="cancelled($event)"
      (close)="closed()"
      (dragClosed)="open.set(false)"
    >
      <span class="sheet-grip" aria-hidden="true"></span>
      <header>
        @if (icon(); as icon) {
          <span class="mark" [class.danger]="danger()" [class.tinted]="tinted()"><app-icon [name]="icon" /></span>
        } @else {
          <img class="logo" [src]="logo()" alt="" />
        }
        <div class="titles">
          <h2 [id]="headingId">{{ heading() }}</h2>
          <p class="subtitle"><ng-content select="[dialogSubtitle]" /></p>
        </div>
        <button
          appButton
          type="button"
          variant="ghost"
          icon="x"
          [iconOnly]="true"
          [small]="true"
          [waiting]="busy()"
          aria-label="Zavřít"
          (click)="open.set(false)"
        ></button>
      </header>
      <div class="body"><ng-content /></div>
      <footer [class.stacked]="stacked()"><ng-content select="[dialogActions]" /></footer>
    </dialog>
  `,
  styleUrl: './dialog.css',
})
export class Dialog {
  readonly heading = input.required<string>();
  readonly icon = input<IconName>();
  /** The address of a picture in place of the icon. */
  readonly logo = input<string>();
  /** A click outside closes the dialog too. */
  readonly dismissible = input(false);
  /** The icon in the tone of a step that removes something. */
  readonly danger = input(false);
  /** The icon on a ground of the same tone. */
  readonly tinted = input(false);
  /** A phone puts the actions under one another: their labels do not fit side by side. */
  readonly stacked = input(false);
  readonly open = model(false);
  /** A request of the dialog is running: the dialog stays open. */
  readonly busy = input(false);

  protected readonly headingId = `dialog-heading-${String(nextDialogId++)}`;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    effect(() => {
      const dialog = this.dialog().nativeElement;
      if (this.open() && !dialog.open) dialog.showModal();
      if (!this.open() && dialog.open) dialog.close();
    });
  }

  protected cancelled(event: Event): void {
    if (this.busy()) event.preventDefault();
  }

  protected closed(): void {
    // The event of an earlier close arrives after the dialog has been opened again.
    if (this.dialog().nativeElement.open) return;
    // The browser closes the dialog on a repeated Escape even when the cancel is prevented.
    if (this.busy() && this.open()) this.dialog().nativeElement.showModal();
    else this.open.set(false);
  }
}
