import { Component, computed, inject, input } from '@angular/core';
import type { IncomeMonthItem } from '../../api/generated/model';
import { Card } from '../../ui/card/card';
import { formatCompact, formatMoney, formatMonth, formatPercent } from '../../ui/format';
import { Help } from '../../ui/help/help';
import { scaled } from '../../ui/private/amount-scale';
import { ChartColumn, ChartColumnTop, ChartMark, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { IncomeBar, forecastStart, incomeSeries } from './columns';
import { IncomeState, IncomeView } from './income-state';
import { IncomeKinds, IncomeYear, incomeYears, kindsTotal, yearLabel } from './years';
import { ChartLegend, LegendItem } from '../../ui/chart-legend/chart-legend';

const viewOptions: readonly SegmentedOption<IncomeView>[] = [
  { value: 'months', label: 'Měsíce' },
  { value: 'years', label: 'Roky' },
];

export const averageHelp =
  'Každý bod je průměr měsíce a 11 předchozích. Vyhladí čtvrtletní výplaty a ukáže, jak se mění běžný měsíční příjem.';

const kindRows: readonly [keyof IncomeKinds, string, string][] = [
  ['dividends', 'Dividendy', 'income-dividends'],
  ['interest', 'Úroky', 'income-interest'],
  ['staking', 'Staking', 'income-staking'],
];

/** The rows of the kinds with any income. */
function kindTooltip(value: IncomeKinds): ChartTooltipRow[] {
  return kindRows
    .filter(([kind]) => value[kind] !== 0)
    .map(([kind, label, tone]) => ({ label, tone, text: formatMoney(value[kind]) }));
}

/** A month as `Prosinec 2025`, a part of it as `1. – 18. 12. 2026`. */
function monthTitle(month: IncomeMonthItem): string {
  const [year = 0, number = 1, first = 1] = month.from.split('-').map(Number);
  const last = Number(month.to.slice(8));
  const days = new Date(Date.UTC(year, number, 0)).getUTCDate();
  if (first === 1 && last === days) return formatMonth(month.from);
  return `${String(first)}. – ${String(last)}. ${String(number)}. ${String(year)}`;
}

/** The income by month with the 12 months' average, or by year, the forecast hatched after its mark. */
@Component({
  selector: 'app-income-chart',
  imports: [ChartLegend, LegendItem, Card, Help, LineChart, Segmented],
  templateUrl: './income-chart.html',
  styleUrl: './income-chart.css',
})
export class IncomeChart {
  readonly months = input.required<readonly IncomeMonthItem[]>();

  protected readonly state = inject(IncomeState);
  protected readonly viewOptions = viewOptions;
  protected readonly averageHelp = averageHelp;
  protected readonly formatAxis = formatCompact;

  private readonly years = computed(() => incomeYears(this.months()));
  protected readonly hasForecast = computed(() => this.months().some((month) => month.forecast));

  protected readonly heading = computed(() =>
    this.state.view() === 'years' ? 'Příjmy po letech' : 'Příjmy po měsících',
  );
  protected readonly subtitle = computed(() =>
    this.state.view() === 'years'
      ? 'čistě, po srážkové dani · nad sloupcem změna proti předchozímu roku'
      : 'čistě, po srážkové dani',
  );

  private readonly bars = computed<IncomeBar[]>(() =>
    this.state.view() === 'years'
      ? this.years().map(({ actual, forecast }) => ({ actual, forecast }))
      : this.months().map((month) => (month.forecast ? { forecast: month } : { actual: month })),
  );
  protected readonly columns = computed<ChartColumn[]>(() =>
    this.state.view() === 'years'
      ? this.years().map((year) => ({
          from: `${String(year.year)}-01-01`,
          to: `${String(year.year)}-12-31`,
          partial: false,
          label: yearLabel(year),
        }))
      : this.months().map((month) => ({ from: month.from, to: month.to, partial: false })),
  );
  protected readonly days = computed(() => this.columns().map((column) => column.from));
  protected readonly series = computed(() =>
    incomeSeries(
      this.bars(),
      this.state.view() === 'years' ? undefined : this.months().map((month) => month.average ?? null),
    ),
  );
  protected readonly mark = computed<ChartMark | undefined>(() => {
    const index = forecastStart(this.bars());
    return index === undefined ? undefined : { index, label: 'odhad' };
  });
  protected readonly tops = computed<(ChartColumnTop | undefined)[] | undefined>(() =>
    this.state.view() === 'years'
      ? this.years().map((year) => ({
          text: formatMoney(year.total),
          short: formatCompact(scaled(year.total)),
          ...(year.change === undefined ? {} : { change: formatPercent(year.change), trend: year.change }),
        }))
      : undefined,
  );
  /** Months narrower than this scroll; on a phone the last 24 months and the forecast fit. */
  protected readonly minColumnWidth = computed(() => (this.state.view() === 'years' ? undefined : 6));

  protected readonly formatDay = computed(() => {
    const titles = new Map(
      this.state.view() === 'years'
        ? this.years().map((year) => [`${String(year.year)}-01-01`, yearLabel(year).replaceAll('\n', ' ')])
        : this.months().map((month) => [month.from, monthTitle(month) + (month.forecast ? ' · odhad' : '')]),
    );
    return (day: string) => titles.get(day) ?? day;
  });

  protected readonly tooltip = computed(() => {
    if (this.state.view() === 'years') {
      const years = this.years();
      return (index: number) => {
        const year = years.at(index);
        return year ? yearTooltip(year) : [];
      };
    }
    const months = this.months();
    return (index: number): ChartTooltipRow[] => {
      const month = months.at(index);
      if (!month) return [];
      return [
        ...kindTooltip(month),
        { label: 'Celkem', text: formatMoney(kindsTotal(month)) },
        ...(month.withheldTax === null || month.withheldTax === undefined
          ? []
          : [{ label: 'sražená daň', text: formatMoney(month.withheldTax) }]),
        ...(month.average === null || month.average === undefined
          ? []
          : [{ label: 'Průměr 12 měsíců', tone: 'income-average', text: formatMoney(month.average) }]),
      ];
    };
  });
}

function yearTooltip(year: IncomeYear): ChartTooltipRow[] {
  const actual = year.actual;
  if (!actual) return [...kindTooltip(year.forecast ?? { dividends: 0, interest: 0, staking: 0 }), total(year)];
  return [
    ...kindTooltip(actual),
    ...(year.forecast ? [{ label: 'odhad zbytku roku', text: formatMoney(kindsTotal(year.forecast)) }] : []),
    total(year),
    { label: 'sražená daň', text: formatMoney(year.withheldTax) },
  ];
}

function total(year: IncomeYear): ChartTooltipRow {
  return {
    label: 'Celkem',
    text: formatMoney(year.total),
    ...(year.change === undefined ? {} : { share: formatPercent(year.change) }),
  };
}
