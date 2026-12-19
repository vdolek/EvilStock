import { Component, ElementRef, afterRenderEffect, input, model, viewChild } from '@angular/core';
import { autoUpdate, computePosition, flip, offset, shift, size } from '@floating-ui/dom';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

let nextPopoverId = 0;

/**
 * A panel floating under the button that opens it; Esc or a press outside closes it. With `inlineOnMobile` a phone
 * shows the panel in place of the button, as part of the page.
 */
@Component({
  selector: 'app-popover',
  imports: [Icon],
  template: `
    <button
      #trigger
      type="button"
      class="trigger button secondary"
      aria-haspopup="dialog"
      [attr.aria-expanded]="open()"
      [attr.aria-controls]="panelId"
      (click)="open.set(!open())"
    >
      <app-icon [name]="icon()" />{{ label() }}<app-icon class="chevron" name="chevron-down" />
    </button>
    <div
      #panel
      class="panel"
      role="dialog"
      tabindex="-1"
      [id]="panelId"
      [attr.aria-label]="heading()"
      (keydown.escape)="open.set(false)"
    >
      <ng-content />
    </div>
  `,
  styleUrl: './popover.css',
  host: {
    '[class.open]': 'open()',
    '[class.inline-on-mobile]': 'inlineOnMobile()',
    '(document:pointerdown)': 'closeOutside($event)',
  },
})
export class Popover {
  readonly label = input.required<string>();
  readonly icon = input.required<IconName>();
  readonly heading = input.required<string>();
  readonly inlineOnMobile = input(false);
  readonly open = model(false);

  protected readonly panelId = `popover-${String(nextPopoverId++)}`;
  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly panel = viewChild.required<ElementRef<HTMLElement>>('panel');

  constructor() {
    afterRenderEffect((onCleanup) => {
      const trigger = this.trigger().nativeElement;
      const panel = this.panel().nativeElement;
      if (!this.open()) return;
      panel.focus();
      const stop = autoUpdate(trigger, panel, () => {
        void computePosition(trigger, panel, {
          placement: 'bottom-start',
          middleware: [
            offset(8),
            flip(),
            shift({ padding: 8 }),
            size({
              padding: 8,
              apply: ({ availableHeight }) => {
                panel.style.setProperty('--popover-available-height', `${String(availableHeight)}px`);
              },
            }),
          ],
        }).then(({ x, y }) => {
          panel.style.setProperty('--popover-x', `${String(x)}px`);
          panel.style.setProperty('--popover-y', `${String(y)}px`);
        });
      });
      onCleanup(() => {
        stop();
        if (panel.contains(panel.ownerDocument.activeElement)) trigger.focus();
      });
    });
  }

  protected closeOutside(event: PointerEvent): void {
    const trigger = this.trigger().nativeElement;
    const panel = this.panel().nativeElement;
    if (this.open() && event.target instanceof Node && !trigger.contains(event.target) && !panel.contains(event.target))
      this.open.set(false);
  }
}
