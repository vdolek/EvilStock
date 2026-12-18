import { Component, computed, input } from '@angular/core';
import type { AllocationItem } from '../../api/generated/model';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { formatDay, formatMoney, formatPercent, formatRate, formatSignedMoney } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Trend } from '../../ui/trend/trend';
import { effectRows, effectTotal } from './effect';
import type { PartRow } from './parts';

/** The profit over the period split by currency into the price, the income and fees, and the move of the rate. */
@Component({
  selector: 'app-currency-effect-card',
  imports: [Card, DataList, Icon, Private, StatTile, Trend],
  templateUrl: './currency-effect-card.html',
  styleUrl: './currency-effect-card.css',
})
export class CurrencyEffectCard {
  readonly item = input.required<AllocationItem>();
  readonly parts = input.required<readonly PartRow[]>();

  protected readonly effect = computed(() => this.item().currencyEffect ?? undefined);
  protected readonly rows = computed(() => effectRows(this.item(), this.parts()));
  protected readonly total = computed(() => {
    const effect = this.effect();
    return effect && effectTotal(effect, this.item().total);
  });
  protected readonly subtitle = computed(
    () => `za období ${formatDay(this.item().from)} – ${formatDay(this.item().to)}`,
  );

  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatRate = formatRate;
}
