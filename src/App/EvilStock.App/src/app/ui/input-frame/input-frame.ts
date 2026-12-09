import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

/** Frames a projected `input` with an optional leading icon; `[inputEnd]` content, such as a button, sits at its end. */
@Component({
  selector: 'app-input-frame',
  imports: [Icon],
  template: `@if (icon(); as icon) {
      <app-icon class="lead" [name]="icon" />
    }
    <ng-content /><ng-content select="[inputEnd]" />`,
  styleUrl: './input-frame.css',
})
export class InputFrame {
  readonly icon = input<IconName>();
}
