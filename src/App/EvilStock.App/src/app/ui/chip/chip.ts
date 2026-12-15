import { Component, model } from '@angular/core';
import { Icon } from '../icon/icon';

/** A check in a selection, shown as a pill; the content is its label. */
@Component({
  selector: 'app-chip',
  imports: [Icon],
  template: `<button type="button" [attr.aria-pressed]="checked()" (click)="checked.set(!checked())">
    @if (checked()) {
      <app-icon name="check" />
    }
    <ng-content />
  </button>`,
  styleUrl: './chip.css',
})
export class Chip {
  readonly checked = model.required<boolean>();
}
