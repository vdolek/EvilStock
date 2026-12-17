import { Component, computed, input } from '@angular/core';
import { formatExactQuantity, formatQuantity } from '../format';
import { Private } from '../private/private';
import { Tooltip } from '../tooltip/tooltip';

/** A rounded quantity of an asset, blurred in the private mode; a tooltip holds the exact one where it was rounded. */
@Component({
  selector: 'app-quantity',
  imports: [Private, Tooltip],
  template: `
    @if (exact(); as exact) {
      <span
        class="rounded"
        appPrivate
        tabindex="0"
        [appTooltip]="prefix() + exact + suffix()"
        [tooltipPrivate]="true"
        >{{ text() }}</span
      >
    } @else {
      <span appPrivate>{{ text() }}</span>
    }
  `,
  // Above the overlay of a linked row.
  styles: '.rounded { position: relative; z-index: 1; }',
})
export class Quantity {
  readonly value = input.required<number>();
  /** A sign before the number: `+`, `−`. */
  readonly prefix = input('');
  /** A unit after the number: ` BTC`. */
  readonly suffix = input('');

  protected readonly text = computed(() => this.prefix() + formatQuantity(this.value()) + this.suffix());
  protected readonly exact = computed(() => {
    const exact = formatExactQuantity(this.value());
    return exact === formatQuantity(this.value()) ? undefined : exact;
  });
}
