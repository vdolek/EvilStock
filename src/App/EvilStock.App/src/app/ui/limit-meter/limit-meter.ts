import { Component, computed, input } from '@angular/core';
import { formatMoney } from '../format';

/** How much of a limit in crowns an amount takes: a bar and the amount left, or that the limit is exceeded. */
@Component({
  selector: 'app-limit-meter',
  template: `
    <div
      class="track"
      role="meter"
      [attr.aria-label]="label()"
      aria-valuemin="0"
      [attr.aria-valuemax]="limit()"
      [attr.aria-valuenow]="clamped()"
    >
      <div class="fill"></div>
    </div>
    <div class="text">
      <span
        ><span class="numeric private-value">{{ formatMoney(value()) }}</span> z limitu
        <span class="numeric">{{ formatMoney(limit()) }}</span></span
      >
      @if (over()) {
        <span class="state">limit překročen</span>
      } @else {
        <span class="state"
          >zbývá <span class="numeric private-value">{{ formatMoney(limit() - value()) }}</span></span
        >
      }
    </div>
  `,
  styleUrl: './limit-meter.css',
  host: { '[class.over]': 'over()', '[style.--fill]': 'fill()' },
})
export class LimitMeter {
  readonly label = input.required<string>();
  readonly value = input.required<number>();
  readonly limit = input.required<number>();

  protected readonly over = computed(() => this.value() > this.limit());
  protected readonly clamped = computed(() => Math.min(Math.max(this.value(), 0), this.limit()));
  protected readonly fill = computed(() => String(this.clamped() / this.limit()));
  protected readonly formatMoney = formatMoney;
}
