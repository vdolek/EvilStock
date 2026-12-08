import { Component, computed, input } from '@angular/core';
import { IconName, icons } from './icons';

/** Decorative: whatever the icon means is said by the text or the `aria-label` beside it. */
@Component({
  selector: 'app-icon',
  template: `<svg viewBox="0 0 24 24" aria-hidden="true" focusable="false">
    @for (d of paths(); track $index) {
      <path [attr.d]="d" />
    }
  </svg>`,
  styleUrl: './icon.css',
})
export class Icon {
  readonly name = input.required<IconName>();

  protected readonly paths = computed(() => icons[this.name()]);
}
