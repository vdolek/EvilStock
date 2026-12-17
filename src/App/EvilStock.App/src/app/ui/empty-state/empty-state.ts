import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

/** An optional icon, a sentence and an optional projected call to action. */
@Component({
  selector: 'app-empty-state',
  imports: [Icon],
  template: `
    @if (icon(); as icon) {
      <span class="mark"><app-icon [name]="icon" /></span>
    }
    <p>{{ text() }}</p>
    <ng-content />
  `,
  styleUrl: './empty-state.css',
})
export class EmptyState {
  readonly icon = input<IconName>();
  readonly text = input.required<string>();
}
