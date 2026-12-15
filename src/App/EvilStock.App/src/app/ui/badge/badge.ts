import { Component, computed, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

export type BadgeTone = 'success' | 'warning' | 'error' | 'info' | 'neutral' | 'accent';

const toneIcons: Record<BadgeTone, IconName | undefined> = {
  success: 'circle-check',
  warning: 'alert-triangle',
  error: 'alert-circle',
  info: 'info-circle',
  neutral: undefined,
  accent: undefined,
};

/** A short state in a tone, with the tone's icon or its own; a neutral or accent badge has none of its own. */
@Component({
  selector: 'app-badge',
  imports: [Icon],
  template: `@if (shownIcon(); as icon) {
      <app-icon [name]="icon" />
    }
    <ng-content />`,
  styleUrl: './badge.css',
  host: { '[class]': 'tone()' },
})
export class Badge {
  readonly tone = input.required<BadgeTone>();
  /** Replaces the tone's icon. */
  readonly icon = input<IconName>();

  protected readonly shownIcon = computed(() => this.icon() ?? toneIcons[this.tone()]);
}
