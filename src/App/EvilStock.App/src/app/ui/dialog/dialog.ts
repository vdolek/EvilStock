import { Component, ElementRef, effect, input, model, viewChild } from '@angular/core';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

let nextDialogId = 0;

/**
 * A modal native `dialog` shown while `open`: an icon, a heading and `[dialogSubtitle]`, the content, and
 * `[dialogActions]` at the bottom. Escape and the close button close it.
 */
@Component({
  selector: 'app-dialog',
  imports: [Button, Icon],
  template: `
    <dialog #dialog [attr.aria-labelledby]="headingId" (close)="open.set(false)">
      <header>
        <span class="mark" [class.danger]="danger()"><app-icon [name]="icon()" /></span>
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
          aria-label="Zavřít"
          (click)="open.set(false)"
        ></button>
      </header>
      <div class="body"><ng-content /></div>
      <footer><ng-content select="[dialogActions]" /></footer>
    </dialog>
  `,
  styleUrl: './dialog.css',
})
export class Dialog {
  readonly heading = input.required<string>();
  readonly icon = input.required<IconName>();
  /** The icon in the tone of a step that removes something. */
  readonly danger = input(false);
  readonly open = model(false);

  protected readonly headingId = `dialog-heading-${String(nextDialogId++)}`;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    effect(() => {
      const dialog = this.dialog().nativeElement;
      if (this.open() && !dialog.open) dialog.showModal();
      if (!this.open() && dialog.open) dialog.close();
    });
  }
}
