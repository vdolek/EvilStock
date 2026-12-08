import { Component, computed, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

export type AlertTone = 'error' | 'warning' | 'success' | 'info';

const toneIcons: Record<AlertTone, IconName> = {
  error: 'alert-circle',
  warning: 'alert-triangle',
  success: 'circle-check',
  info: 'info-circle',
};

/** An error is announced at once (`role="alert"`), any other tone politely (`role="status"`). */
@Component({
  selector: 'app-alert',
  imports: [Icon],
  template: `<app-icon [name]="icon()" />
    <div class="text"><ng-content /></div>`,
  styleUrl: './alert.css',
  host: {
    '[class]': 'tone()',
    '[attr.role]': "tone() === 'error' ? 'alert' : 'status'",
  },
})
export class Alert {
  readonly tone = input.required<AlertTone>();
  /** Overrides the tone's icon, such as a lock for a locked account. */
  readonly iconName = input<IconName>();

  protected readonly icon = computed(() => this.iconName() ?? toneIcons[this.tone()]);
}
