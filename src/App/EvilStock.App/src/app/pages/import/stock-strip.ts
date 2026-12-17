import { Component, computed, input } from '@angular/core';
import { formatCurrencyUnitPrice, formatDay } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';

/** A stock by its mark, name, symbol, exchange, currency and last close; projected content sits at its end. */
@Component({
  selector: 'app-stock-strip',
  imports: [Icon],
  template: `
    <span class="mark" aria-hidden="true">{{ mark() }}</span>
    <div class="text">
      <p class="title">
        <strong class="name">{{ name() }}</strong> <span class="symbol">{{ symbol() }}</span>
      </p>
      <p class="facts">
        @if (exchange(); as exchange) {
          <span class="fact"><app-icon name="building-bank" />{{ exchange }}</span>
        }
        <span class="fact"><app-icon name="currency-dollar" />{{ currency() }}</span>
        @let close = price();
        @let closeDay = priceDay();
        @if (close !== undefined && closeDay !== undefined) {
          <span class="fact">
            <app-icon name="chart-area-line" /><span class="numeric">{{
              formatCurrencyUnitPrice(close, currency())
            }}</span>
            k
            {{ formatDay(closeDay) }}
          </span>
        }
      </p>
    </div>
    <div class="end"><ng-content /></div>
  `,
  styleUrl: './stock-strip.css',
})
export class StockStrip {
  readonly symbol = input.required<string>();
  readonly name = input.required<string>();
  readonly exchange = input<string | null>();
  readonly currency = input.required<string>();
  readonly price = input<number>();
  readonly priceDay = input<string>();

  protected readonly mark = computed(() => (this.symbol().split('.')[0] ?? '').slice(0, 4));
  protected readonly formatCurrencyUnitPrice = formatCurrencyUnitPrice;
  protected readonly formatDay = formatDay;
}
