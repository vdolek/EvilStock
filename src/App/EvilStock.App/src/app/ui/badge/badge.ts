import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

export type BadgeTone = 'success' | 'warning' | 'error' | 'info';

const toneIcons: Record<BadgeTone, IconName> = {
  success: 'circle-check',
  warning: 'alert-triangle',
  error: 'alert-circle',
  info: 'info-circle',
};

/** A short state in a tone, with the tone's icon or its own. */
@Component({
  selector: 'app-badge',
  imports: [Icon],
  template: `<app-icon [name]="icon() ?? icons[tone()]" /><ng-content />`,
  styleUrl: './badge.css',
  host: { '[class]': 'tone()' },
})
export class Badge {
  readonly tone = input.required<BadgeTone>();
  /** Replaces the tone's icon. */
  readonly icon = input<IconName>();

  protected readonly icons = toneIcons;
}
