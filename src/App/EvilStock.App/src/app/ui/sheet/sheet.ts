import { Component, ElementRef, afterRenderEffect, input, model, viewChild } from '@angular/core';
import { Button } from '../button/button';
import { DragClose } from './drag-close';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

let nextSheetId = 0;

/**
 * Content that lies in the page on a desktop with no frame of its own and, on a phone, is hidden until `open`, then
 * rises from the bottom edge over the content under a heading, with `[sheetFooter]` at the bottom.
 */
@Component({
  selector: 'app-sheet',
  imports: [Button, DragClose, Icon],
  template: `
    <div class="backdrop" aria-hidden="true" (click)="open.set(false)"></div>
    <section
      #panel
      appDragClose
      class="panel"
      tabindex="-1"
      [attr.role]="open() ? 'dialog' : 'region'"
      [attr.aria-modal]="open() || null"
      [attr.aria-labelledby]="headingId"
      (keydown.escape)="escape($event)"
      (dragClosed)="open.set(false)"
    >
      <span class="sheet-grip" aria-hidden="true"></span>
      <header>
        <h2 [id]="headingId"><app-icon [name]="icon()" />{{ heading() }}</h2>
        <button
          class="close"
          appButton
          type="button"
          variant="ghost"
          icon="x"
          [iconOnly]="true"
          aria-label="Zavřít"
          (click)="open.set(false)"
        ></button>
      </header>
      <div class="body"><ng-content /></div>
      <footer><ng-content select="[sheetFooter]" /></footer>
    </section>
  `,
  styleUrl: './sheet.css',
  host: { '[class.open]': 'open()' },
})
export class Sheet {
  readonly heading = input.required<string>();
  readonly icon = input.required<IconName>();
  readonly open = model(false);

  protected readonly headingId = `sheet-heading-${String(nextSheetId++)}`;
  private readonly panel = viewChild.required<ElementRef<HTMLElement>>('panel');
  private opener: HTMLElement | null = null;

  /** Escape in a layer over the sheet, such as a calendar, closes that layer alone. */
  protected escape(event: Event): void {
    if (event.target instanceof Element && event.target.closest('[popover]')) return;
    this.open.set(false);
  }

  constructor() {
    afterRenderEffect(() => {
      const panel = this.panel().nativeElement;
      if (this.open()) {
        const active = panel.ownerDocument.activeElement;
        this.opener = active instanceof HTMLElement ? active : null;
        panel.focus();
      } else if (this.opener) {
        this.opener.focus();
        this.opener = null;
      }
    });
  }
}
