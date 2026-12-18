import { Component, input, signal } from '@angular/core';
import { Button } from '../button/button';
import { Tooltip } from '../tooltip/tooltip';

/** A button that copies a value as text; its icon turns to a check once copied. */
@Component({
  selector: 'app-copy-value',
  imports: [Button, Tooltip],
  template: `<button
      appButton
      type="button"
      variant="ghost"
      [icon]="copied() === 'copied' ? 'check' : 'copy'"
      [iconOnly]="true"
      [small]="true"
      [attr.aria-label]="label()"
      [appTooltip]="label()"
      (click)="copy()"
    ></button>
    <span class="status" role="status">{{
      copied() === 'copied' ? 'Zkopírováno' : copied() === 'failed' ? 'Nepodařilo se zkopírovat' : ''
    }}</span>`,
  styles: `
    :host {
      display: inline-flex;
      flex: none;
    }

    .status {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip-path: inset(50%);
      white-space: nowrap;
    }
  `,
})
export class CopyValue {
  readonly value = input.required<string>();
  readonly label = input.required<string>();

  protected readonly copied = signal<'copied' | 'failed' | undefined>(undefined);

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.value());
      this.copied.set('copied');
    } catch {
      this.copied.set('failed');
    }
  }
}
