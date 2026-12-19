import { Component, computed, inject, input } from '@angular/core';
import { amountScale } from '../private/amount-scale';
import { PrivateMode } from '../private/private-mode';

const crowns = new Intl.NumberFormat('cs-CZ', { maximumFractionDigits: 0 });

/**
 * How much of a limit in crowns an amount takes: a bar and the amount left, or that the limit is exceeded. The limit
 * is a rule, so it never scales with the sample amounts; the amount does. Blurred, the bar stays empty and the
 * state has no colour.
 */
@Component({
  selector: 'app-limit-meter',
  template: `
    <div
      class="track private-value"
      role="meter"
      [attr.aria-label]="label()"
      aria-valuemin="0"
      [attr.aria-valuemax]="limit()"
      [attr.aria-valuenow]="privateMode.mode() === 'blur' ? null : clamped()"
    >
      <div class="fill"></div>
    </div>
    <div class="text">
      <span
        ><span class="numeric private-value">{{ money(shown()) }}</span> z limitu
        <span class="numeric">{{ money(limit()) }}</span></span
      >
      @if (over()) {
        <span class="state private-value">limit překročen</span>
      } @else {
        <span class="state private-value"
          >zbývá <span class="numeric">{{ money(limit() - shown()) }}</span></span
        >
      }
    </div>
  `,
  styleUrl: './limit-meter.css',
  host: { '[class.over]': 'over()', '[class.blurred]': 'blurred()', '[style.--fill]': 'fill()' },
})
export class LimitMeter {
  protected readonly privateMode = inject(PrivateMode);

  readonly label = input.required<string>();
  readonly value = input.required<number>();
  readonly limit = input.required<number>();

  /** The amount as it shows, the sample one in the sample mode. */
  protected readonly shown = computed(() => this.value() * amountScale());
  protected readonly over = computed(() => this.shown() > this.limit());
  protected readonly clamped = computed(() => Math.min(Math.max(this.shown(), 0), this.limit()));
  protected readonly blurred = computed(() => this.privateMode.mode() === 'blur');
  protected readonly fill = computed(() => (this.blurred() ? '0' : String(this.clamped() / this.limit())));

  protected money(value: number): string {
    return `${crowns.format(value)} Kč`;
  }
}
