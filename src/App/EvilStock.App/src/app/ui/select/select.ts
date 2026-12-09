import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

/** Frames a projected native `select` like a field, with a leading icon and a chevron. */
@Component({
  selector: 'app-select',
  imports: [Icon],
  template: `<app-icon class="lead" [name]="icon()" /><ng-content /><app-icon class="chevron" name="chevron-down" />`,
  styleUrl: './select.css',
})
export class Select {
  readonly icon = input.required<IconName>();
}
