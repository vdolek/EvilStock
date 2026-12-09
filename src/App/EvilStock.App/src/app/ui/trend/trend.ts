import { Component, computed, input } from '@angular/core';
import { Icon } from '../icon/icon';

/** A signed number in the colour of a gain or a loss, with an arrow; zero is neutral. */
@Component({
  selector: 'app-trend',
  imports: [Icon],
  template: `@if (direction(); as direction) {
      <app-icon [name]="direction === 'gain' ? 'arrow-up-right' : 'arrow-down-right'" />
    }
    {{ text() }}`,
  styleUrl: './trend.css',
  host: { class: 'numeric', '[class]': 'direction() ?? "flat"' },
})
export class Trend {
  /** Decides the direction. */
  readonly value = input.required<number>();
  readonly text = input.required<string>();

  protected readonly direction = computed(() => {
    const value = this.value();
    if (value > 0) return 'gain';
    if (value < 0) return 'loss';
    return undefined;
  });
}
