import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { Tooltip } from '../tooltip/tooltip';

/** An information icon that explains `heading` in a tooltip. */
@Component({
  selector: 'app-help',
  imports: [Icon, Tooltip],
  template: `<button
    type="button"
    [attr.aria-label]="'Co je ' + heading().toLocaleLowerCase('cs')"
    [appTooltip]="text()"
    [tooltipHeading]="heading()"
  >
    <app-icon name="info-circle" />
  </button>`,
  styleUrl: './help.css',
})
export class Help {
  readonly heading = input.required<string>();
  readonly text = input.required<string>();
}
