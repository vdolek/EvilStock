import { Component, computed, inject, input } from '@angular/core';
import type { AllocationItem } from '../../api/generated/model';
import { zoomBackLabels } from '../../investments/period';
import { Selection } from '../../investments/selection';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { formatCompact, formatDay, formatMoney, formatPercent, formatRate, formatSignedMoney } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { ChartSeries, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { Private } from '../../ui/private/private';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Trend } from '../../ui/trend/trend';
import { effectLines, effectRows, effectTotal } from './effect';
import type { PartRow } from './parts';
import { ChartLegend, LegendItem } from '../../ui/chart-legend/chart-legend';

/** The profit over the period split by currency into the price, the income and fees, and the move of the rate. */
@Component({
  selector: 'app-currency-effect-card',
  imports: [ChartLegend, LegendItem, Button, Card, DataList, Icon, LineChart, Private, StatTile, Trend],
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

  protected readonly selection = inject(Selection);
  protected readonly zoomBackLabels = zoomBackLabels;
  protected readonly lines = computed(() => effectLines(this.item(), this.rows()));
  protected readonly series = computed<ChartSeries[]>(() =>
    this.lines().map((line) => ({
      name: line.name,
      kind: 'line',
      color: line.tone === 'part-total' ? '--color-text' : `--color-${line.tone}`,
      values: line.values,
    })),
  );
  protected readonly tooltip = computed(() => {
    const lines = this.lines();
    return (index: number): ChartTooltipRow[] =>
      lines.map((line) => {
        const value = line.values[index] ?? 0;
        return { label: line.name, tone: line.tone, text: formatSignedMoney(value), trend: value };
      });
  });

  protected readonly formatCompact = formatCompact;
  protected readonly formatDay = formatDay;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatRate = formatRate;
}
