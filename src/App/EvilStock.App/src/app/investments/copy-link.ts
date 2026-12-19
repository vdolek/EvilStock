import { Component, DOCUMENT, inject, linkedSignal } from '@angular/core';
import { Button } from '../ui/button/button';
import { Tooltip } from '../ui/tooltip/tooltip';
import { Selection } from './selection';

/** A button that copies the address of the selection; its icon turns to a check once copied. */
@Component({
  selector: 'app-copy-link',
  imports: [Button, Tooltip],
  template: `<button
      appButton
      class="page-action"
      type="button"
      [icon]="copied() === 'copied' ? 'check' : 'link'"
      [iconOnly]="true"
      [small]="true"
      aria-label="Zkopírovat odkaz na výběr"
      appTooltip="Zkopírovat odkaz na výběr"
      (click)="copyLink()"
    ></button>
    <span class="status" role="status">{{
      copied() === 'copied' ? 'Odkaz zkopírován' : copied() === 'failed' ? 'Odkaz se nepodařilo zkopírovat' : ''
    }}</span>`,
  styles: `
    :host {
      display: flex;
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
export class CopyLink {
  private readonly document = inject(DOCUMENT);
  private readonly selection = inject(Selection);

  /** The outcome of copying the address, until the selection changes. */
  protected readonly copied = linkedSignal<unknown, 'copied' | 'failed' | undefined>({
    source: this.selection.params,
    computation: () => undefined,
  });

  protected async copyLink(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.document.location.href);
      this.copied.set('copied');
    } catch {
      this.copied.set('failed');
    }
  }
}
