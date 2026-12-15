import { Component, computed, input, output } from '@angular/core';
import type { InvestmentHistoryItem } from '../../api/generated/model';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCompact, formatDay, formatMoney, formatPercent, formatSignedMoney } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Button } from '../../ui/button/button';
import { ChartSeries, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { DayRange } from '../../ui/calendar/day';
import { Private } from '../../ui/private/private';
import { Trend } from '../../ui/trend/trend';
import { Period } from './period';

const periodTitles: Record<Period, string> = {
  start: 'od začátku',
  year: 'letos',
  months12: '12 měsíců',
  months3: '3 měsíce',
  month: 'měsíc',
  custom: 'vlastní období',
};

const backLabels: Record<Period, string> = {
  start: 'Zpět na celé období',
  year: 'Zpět na letošek',
  months12: 'Zpět na 12 měsíců',
  months3: 'Zpět na 3 měsíce',
  month: 'Zpět na měsíc',
  custom: 'Zpět na předchozí období',
};

/**
 * The selection's value on the end day with its profit and return over the period and the period's first and last day,
 * above the chart of the period.
 */
@Component({
  selector: 'app-value-card',
  imports: [Button, EmptyState, Icon, LineChart, Private, Trend],
  templateUrl: './value-card.html',
  styleUrl: './value-card.css',
  host: { role: 'region', 'aria-label': 'Hodnota' },
})
export class ValueCard {
  readonly history = input.required<InvestmentHistoryItem>();
  readonly period = input.required<Period>();
  /** The period in words, such as "od začátku". */
  readonly periodName = input.required<string>();
  /** When the prices are from; none for a past day. */
  readonly pricesNote = input<string>();
  /** The period chosen before a zoom into the chart, while the zoom stays chosen. */
  readonly back = input<Period>();
  readonly zoomTo = output<DayRange>();
  readonly zoomOut = output();

  protected readonly last = computed(() => this.history().days.at(-1));
  protected readonly days = computed(() => this.history().days.map((day) => day.day));
  protected readonly series = computed<ChartSeries[]>(() => {
    const days = this.history().days;
    return [
      { name: 'Hodnota', kind: 'area', values: days.map((day) => day.value) },
      { name: 'Investováno', kind: 'step', values: days.map((day) => day.invested) },
    ];
  });
  protected readonly tooltip = computed(() => {
    const days = this.history().days;
    return (index: number): ChartTooltipRow[] => {
      const day = days.at(index);
      if (!day) return [];
      return [
        { label: 'Hodnota', text: formatMoney(day.value) },
        { label: 'Investováno', text: formatMoney(day.invested) },
        { label: 'Zisk', text: formatSignedMoney(day.profit), trend: day.profit },
      ];
    };
  });

  protected readonly title = computed(() => periodTitles[this.period()]);
  protected readonly backLabels = backLabels;

  protected readonly formatCompact = formatCompact;
  protected readonly formatDay = formatDay;
  protected readonly formatMoney = formatMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatSignedMoney = formatSignedMoney;
}
