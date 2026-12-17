import { Component, computed, inject, input, output } from '@angular/core';
import type { InvestmentHistoryItem } from '../../api/generated/model';
import { EmptyState } from '../../ui/empty-state/empty-state';
import {
  formatAxisPercent,
  formatCompact,
  formatDay,
  formatMoney,
  formatPercent,
  formatSignedMoney,
  plural,
} from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Button } from '../../ui/button/button';
import { ChartColumn, ChartSeries, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { DayRange } from '../../ui/calendar/day';
import { ChartMarkers } from '../../ui/line-chart/markers';
import { Private } from '../../ui/private/private';
import { Help } from '../../ui/help/help';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Switch } from '../../ui/switch/switch';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Trend } from '../../ui/trend/trend';
import { monthlyDeposits } from './deposits';
import { ChartView } from '../filter';
import { Period } from '../period';
import { Selection } from '../selection';

function outflowTitle(count: number): string {
  return count === 1 ? 'Výběr' : `${String(count)} ${plural(count, 'výběr', 'výběry', 'výběrů')}`;
}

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

const viewOptions: readonly SegmentedOption<ChartView>[] = [
  { value: 'value', label: 'Hodnota', icon: 'chart-area-line', tone: 'value' },
  { value: 'profit', label: 'Zisk', icon: 'coins', tone: 'profit' },
  { value: 'return', label: 'Výnos', icon: 'percentage', tone: 'return' },
  { value: 'deposits', label: 'Vklady', icon: 'pig-money', tone: 'deposits' },
];

const monthNames = [
  'leden',
  'únor',
  'březen',
  'duben',
  'květen',
  'červen',
  'červenec',
  'srpen',
  'září',
  'říjen',
  'listopad',
  'prosinec',
];

/** A month as `červen 2025`, a part of it as `15. – 30. 6. 2025`. */
function formatColumn(column: ChartColumn): string {
  const [year = 0, month = 1, date = 1] = column.from.split('-').map(Number);
  if (!column.partial) return `${monthNames[month - 1] ?? ''} ${String(year)}`;
  const last = Number(column.to.slice(8));
  return `${String(date)}. – ${String(last)}. ${String(month)}. ${String(year)}`;
}

const viewNames: Record<ChartView, string | undefined> = {
  value: undefined,
  profit: 'zisk',
  return: 'časově vážený výnos',
  deposits: 'vklady',
};

const chartLabels: Record<ChartView, string> = {
  value: 'Graf hodnoty a investované částky',
  profit: 'Graf zisku',
  return: 'Graf časově váženého výnosu',
  deposits: 'Graf vkladů a výběrů po měsících',
};

/**
 * The chart of the period in one of its views with the view's number at the end day: the value with its profit and
 * return, the profit, the time-weighted return, or the deposits and withdrawals by month with the average deposit per
 * month. The profit and the return count from the period's first day.
 */
@Component({
  selector: 'app-value-card',
  imports: [Button, EmptyState, Help, Icon, LineChart, Private, Segmented, Switch, Tooltip, Trend],
  templateUrl: './value-card.html',
  styleUrl: './value-card.css',
  host: { role: 'region', 'aria-label': 'Vývoj' },
})
export class ValueCard {
  private readonly selection = inject(Selection);

  readonly history = input.required<InvestmentHistoryItem>();
  readonly period = input.required<Period>();
  /** The period in words, such as "od začátku". */
  readonly periodName = input.required<string>();
  readonly view = input<ChartView>('value');
  /** The value chart adds back what left the selection in the period. */
  readonly addOutflows = input(false);
  /** When the prices are from; none for a past day. */
  readonly pricesNote = input<string>();
  /** The period chosen before a zoom into the chart, while the zoom stays chosen. */
  readonly back = input<Period>();
  readonly viewChange = output<ChartView>();
  readonly addOutflowsChange = output<boolean>();
  readonly zoomTo = output<DayRange>();
  readonly zoomOut = output();

  protected readonly last = computed(() => this.history().days.at(-1));
  protected readonly deposits = computed(() => {
    const history = this.history();
    return monthlyDeposits(
      history.period.from,
      history.period.to,
      history.inflows,
      history.outflows,
      this.selection.names(),
    );
  });
  /** The months of the deposits' chart; none in the other views. */
  protected readonly columns = computed<ChartColumn[] | undefined>(() =>
    this.view() === 'deposits' ? this.deposits().months : undefined,
  );
  protected readonly days = computed(() => {
    const columns = this.columns();
    return columns ? columns.map((column) => column.from) : this.history().days.map((day) => day.day);
  });
  /** The chart's days as words: a day, or the month of a column. */
  protected readonly formatChartDay = computed(() => {
    const columns = this.columns();
    if (!columns) return formatDay;
    return (day: string) => {
      const column = columns.find((candidate) => candidate.from === day);
      return column ? formatColumn(column) : formatDay(day);
    };
  });
  /** The profit of each day since the period's first day. */
  private readonly profits = computed(() => {
    const history = this.history();
    const start = (history.days.at(-1)?.profit ?? 0) - history.period.profit;
    return history.days.map((day) => day.profit - start);
  });
  protected readonly series = computed<ChartSeries[]>(() => {
    const days = this.history().days;
    switch (this.view()) {
      case 'value':
        return this.addOutflows()
          ? [
              { name: 'Hodnota + výběry', kind: 'area', values: days.map((day) => day.value + day.outflows) },
              { name: 'Skutečná hodnota', kind: 'faint', values: days.map((day) => day.value) },
              {
                name: 'Investováno + výběry',
                kind: 'step',
                values: days.map((day) => day.invested + day.investedOutflows),
              },
            ]
          : [
              { name: 'Hodnota', kind: 'area', values: days.map((day) => day.value) },
              { name: 'Investováno', kind: 'step', values: days.map((day) => day.invested) },
            ];
      case 'profit':
        return [{ name: 'Zisk', kind: 'area', tone: 'profit', values: this.profits() }];
      case 'return':
        return [{ name: 'Výnos', kind: 'area', tone: 'return', values: days.map((day) => day.timeWeightedReturn) }];
      case 'deposits': {
        const deposits = this.deposits();
        return [
          { name: 'Vklady', kind: 'bar', tone: 'deposits', values: deposits.months.map((month) => month.deposits) },
          { name: 'Výběry', kind: 'bar', tone: 'outflows', values: deposits.months.map((month) => -month.withdrawals) },
          { name: 'Průměrný vklad za měsíc', kind: 'level', values: [deposits.average] },
        ];
      }
    }
  });
  protected readonly tooltip = computed(() => {
    const days = this.history().days;
    const profits = this.profits();
    const view = this.view();
    const added = this.addOutflows();
    const months = this.deposits().months;
    return (index: number): ChartTooltipRow[] => {
      if (view === 'deposits') {
        const month = months.at(index);
        if (!month) return [];
        const net = month.deposits - month.withdrawals;
        const transfers = month.transfers.reduce((sum, transfer) => sum + transfer.amount, 0);
        return [
          { label: 'Vklady', text: formatMoney(month.deposits) },
          ...(transfers > 0
            ? [
                { label: 'Přímé vklady', text: formatMoney(month.deposits - transfers) },
                ...month.transfers.map((transfer) => ({ label: transfer.label, text: formatMoney(transfer.amount) })),
              ]
            : []),
          { label: 'Výběry', text: formatMoney(month.withdrawals > 0 ? -month.withdrawals : 0) },
          { label: 'Čistě', text: formatSignedMoney(net), trend: net },
        ];
      }
      const day = days.at(index);
      if (!day) return [];
      switch (view) {
        case 'value':
          if (added)
            return [
              { label: 'Hodnota + výběry', text: formatMoney(day.value + day.outflows) },
              { label: 'Skutečná hodnota', text: formatMoney(day.value) },
              { label: 'Vybráno za období', text: formatMoney(day.outflows) },
              { label: 'Investováno + výběry', text: formatMoney(day.invested + day.investedOutflows) },
              { label: 'Zisk', text: formatSignedMoney(day.profit), trend: day.profit },
            ];
          return [
            { label: 'Hodnota', text: formatMoney(day.value) },
            { label: 'Investováno', text: formatMoney(day.invested) },
            { label: 'Zisk', text: formatSignedMoney(day.profit), trend: day.profit },
          ];
        case 'profit':
          return [
            { label: 'Zisk za období', text: formatSignedMoney(profits[index]), trend: profits[index] },
            { label: 'Hodnota', text: formatMoney(day.value) },
            { label: 'Investováno', text: formatMoney(day.invested) },
          ];
        case 'return':
          return [
            {
              label: 'Časově vážený výnos',
              text: formatPercent(day.timeWeightedReturn),
              trend: day.timeWeightedReturn,
            },
          ];
      }
    };
  });

  /** What left the selection, marked under the value's chart; the other views keep the rail empty. */
  protected readonly markers = computed<ChartMarkers>(() => {
    const history = this.history();
    const days = this.days();
    const names = this.selection.names();
    const items =
      this.view() === 'value'
        ? history.outflows.map((outflow) => ({
            index: days.indexOf(outflow.day),
            label: outflow.targetPortfolioId
              ? `Převod na ${names.ofId(outflow.targetPortfolioId)?.short ?? outflow.targetPortfolio ?? ''}`
              : (names.ofId(outflow.portfolioId)?.short ?? `${outflow.account} · ${outflow.portfolio}`),
            amount: outflow.amount,
          }))
        : [];
    return { items, title: outflowTitle, formatAmount: formatMoney };
  });
  protected readonly chartLabel = computed(() => `${chartLabels[this.view()]} ${this.periodName()}`);
  protected readonly formatAxis = computed(() => (this.view() === 'return' ? formatAxisPercent : formatCompact));
  protected readonly title = computed(() => periodTitles[this.period()]);
  /** What the number above the chart is, where the view is not the value. */
  protected readonly viewName = computed(() => viewNames[this.view()]);
  protected readonly viewOptions = viewOptions;
  protected readonly outflowsHelp =
    'Čára hodnoty se zvedne o vše, co od začátku období odešlo z výběru (výběry a převody do portfolií mimo výběr), čára investované částky o investovanou částku, která s tím odešla. Výběr pak v grafu neudělá propad a zisk zůstane stejný. Velké číslo a dlaždice ukazují dál skutečnou hodnotu.';
  protected readonly backLabels = backLabels;

  protected readonly formatDay = formatDay;
  protected readonly formatMoney = formatMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatSignedMoney = formatSignedMoney;
}
