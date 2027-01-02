import { RouterLink } from '@angular/router';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { getProjectionResource } from '../../api/generated';
import type { ProjectionItem } from '../../api/generated/model';
import { CopyLink } from '../../investments/copy-link';
import { NoTransactions } from '../../investments/no-transactions/no-transactions';
import { daysBetween, firstDay } from '../../investments/period';
import { Selection } from '../../investments/selection';
import { SelectionPicker } from '../../investments/selection-picker';
import { selectionWithoutPrice } from '../../investments/without-price';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { monthOf } from '../../ui/calendar/day';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import {
  formatCompact,
  formatCount,
  formatDay,
  formatMoney,
  formatPercent,
  formatShare,
  formatSignedMoney,
  plural,
} from '../../ui/format';
import { Help } from '../../ui/help/help';
import { Icon } from '../../ui/icon/icon';
import { ChartSeries, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { lastDayOf } from '../../ui/month-calendar/months';
import { PageHeader } from '../../ui/page-header/page-header';
import { analysisDefinition } from '../../shell/navigation';
import { Private } from '../../ui/private/private';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Spinner } from '../../ui/spinner/spinner';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Trend } from '../../ui/trend/trend';
import { HorizonPicker } from './horizon-picker';
import { Deposits, Model, ProjectionState } from './projection-state';
import { yearRows } from './year-rows';
import { ChartLegend, LegendItem } from '../../ui/chart-legend/chart-legend';

export type Scenario = 'pessimistic' | 'realistic' | 'optimistic';

const depositOptions: readonly SegmentedOption<Deposits>[] = [
  { value: 'none', label: 'Bez vkladů', shortLabel: 'Bez', icon: 'ban' },
  { value: 'average', label: 'Jako dosud · průměr', shortLabel: 'Průměr', icon: 'equal' },
  { value: 'trend', label: 'Jako dosud · trend', shortLabel: 'Trend', icon: 'trending-up' },
];

const modelOptions: readonly SegmentedOption<Model>[] = [
  { value: 'prior', label: 'Jen předpoklad', shortLabel: 'Předpoklad', icon: 'scale' },
  { value: 'anchored', label: 'Ukotvený', icon: 'anchor' },
  { value: 'history', label: 'Jen historie', shortLabel: 'Historie', icon: 'history' },
];

const scenarioOptions: readonly SegmentedOption<Scenario>[] = [
  { value: 'pessimistic', label: 'Pesimistický' },
  { value: 'realistic', label: 'Realistický' },
  { value: 'optimistic', label: 'Optimistický' },
];

/** A projection with the start, the selection and the model it was asked for. */
interface ShownProjection {
  item: ProjectionItem;
  from?: string;
  selection: string;
  model: Model;
}

/** A count of months as years and months: `4 roky 9 měsíců`. */
export function formatMonths(months: number): string {
  const years = Math.floor(months / 12);
  const rest = months % 12;
  const parts = [
    years > 0 ? `${formatCount(years)} ${plural(years, 'rok', 'roky', 'let')}` : '',
    rest > 0 || years === 0 ? `${formatCount(rest)} ${plural(rest, 'měsíc', 'měsíce', 'měsíců')}` : '',
  ];
  return parts.filter((part) => part !== '').join(' ');
}

@Component({
  selector: 'app-projection',
  imports: [
    RouterLink,
    ChartLegend,
    LegendItem,
    Alert,
    BusyOverlay,
    Button,
    Card,
    CopyLink,
    DataList,
    EmptyState,
    Help,
    HorizonPicker,
    Icon,
    LineChart,
    NoTransactions,
    PageHeader,
    Private,
    Segmented,
    SelectionPicker,
    Spinner,
    StatTile,
    Trend,
  ],
  templateUrl: './projection.html',
  styleUrls: ['../../investments/board.css', './projection.css'],
  providers: [Selection, ProjectionState],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Projection {
  protected readonly selection = inject(Selection);
  protected readonly state = inject(ProjectionState);
  protected readonly accounts = this.selection.accounts;
  protected readonly definition = analysisDefinition('/projection');

  protected readonly projection = getProjectionResource(this.state.params);
  /** The selection the projection is asked for. */
  private readonly selectionKey = computed(() => JSON.stringify(this.selection.portfolioParams() ?? null));
  /** The projection shown; the last one stays while the next one loads or the range is invalid. */
  private readonly shown = linkedSignal<
    { value?: ProjectionItem; waiting: boolean; from?: string; selection: string; model: Model },
    ShownProjection | undefined
  >({
    source: () => ({
      value: this.projection.hasValue() ? this.projection.value() : undefined,
      waiting: this.projection.isLoading() || this.state.rangeError() !== undefined,
      from: this.state.params()?.from,
      selection: this.selectionKey(),
      model: this.state.model(),
    }),
    computation: (source, previous) => {
      if (source.waiting) return previous?.value;
      return (
        source.value && { item: source.value, from: source.from, selection: source.selection, model: source.model }
      );
    },
  });
  protected readonly data = computed(() => this.shown()?.item);
  /** The model of the projection shown. */
  protected readonly model = computed(() => this.shown()?.model ?? this.state.model());
  /** The month of the selection's first transaction, known from the last projection of the selection that started there. */
  protected readonly firstMonth = linkedSignal<{ shown?: ShownProjection; selection: string }, string | undefined>({
    source: () => ({ shown: this.shown(), selection: this.selectionKey() }),
    computation: ({ shown, selection }, previous) => {
      const first = shown?.item.history[0];
      if (shown?.selection === selection && !shown.from && first) return monthOf(first.day);
      return previous?.source.selection === selection ? previous.value : undefined;
    },
  });
  /** The first day of the history shown. */
  protected readonly start = computed(() => this.state.range().from ?? this.firstMonth());
  /** The last projected month: the end of the range. */
  protected readonly end = computed(() => this.data()?.months.at(-1));
  protected readonly rows = computed(() => yearRows(this.data()?.months ?? []));

  protected readonly basisSubtitle = computed(
    () =>
      `${{ anchored: 'Výnos ukotvený k dlouhodobému předpokladu', history: 'Výnos jen z historie', prior: 'Výnos i kolísání jen z dlouhodobého předpokladu' }[this.model()]} · geometrický Brownův pohyb · 10 000 simulací · scénáře jsou 10., 50. a 90. percentil`,
  );

  /** The deposit of the first whole month after today, or of the first month scaled back from its part. */
  protected readonly nextDeposit = computed(() => {
    const months = this.data()?.months ?? [];
    const today = this.selection.today();
    const thisMonth = today.slice(0, 7);
    const whole = months.find((month) => !month.day.startsWith(thisMonth) && month.day === lastDayOf(month.day));
    if (whole) return whole.deposit;
    const first = months.at(0);
    if (!first) return 0;
    // A step deposits its share of the month's days.
    const share = daysBetween(today, first.day) / Number(lastDayOf(first.day).slice(8));
    return share > 0 ? first.deposit / share : first.deposit;
  });

  /** The ends of the months of the history, today and the ends of the projected months. */
  protected readonly chartDays = computed(() => {
    const data = this.data();
    return data ? [...data.history.map((point) => point.day), ...data.months.map((month) => month.day)] : [];
  });
  /** Today's place on the chart, where the history ends and the projection starts. */
  private readonly todayIndex = computed(() => (this.data()?.history.length ?? 0) - 1);
  protected readonly chartMark = computed(() => ({ index: this.todayIndex(), label: 'Dnes' }));
  protected readonly chartSeries = computed<ChartSeries[]>(() => {
    const data = this.data();
    if (!data) return [];
    const past = data.history.map(() => null);
    const today = data.history.at(-1)?.value ?? null;
    const scenario = (name: string, tone: Scenario) => ({
      name,
      kind: 'dashed' as const,
      tone,
      values: [...past.slice(1), today, ...data.months.map((month) => month[tone].value)],
    });
    return [
      {
        name: 'Skutečná hodnota',
        kind: 'area',
        values: [...data.history.map((point) => point.value), ...data.months.map(() => null)],
      },
      scenario('Optimistický', 'optimistic'),
      scenario('Realistický', 'realistic'),
      scenario('Pesimistický', 'pessimistic'),
      {
        name: 'Investováno',
        kind: 'dotted',
        values: [...data.history.map((point) => point.invested), ...data.months.map((month) => month.invested)],
      },
    ];
  });
  protected readonly chartBand = computed(() => {
    const series = this.chartSeries();
    const values = (tone: Scenario) => series.find((line) => line.tone === tone)?.values ?? [];
    return { lower: values('pessimistic'), upper: values('optimistic') };
  });
  /** The popup of a day: the value and the invested amount in the history, the scenarios after today. */
  protected readonly chartTooltip = computed(() => {
    const data = this.data();
    const todayIndex = this.todayIndex();
    return (index: number): ChartTooltipRow[] => {
      const point = data?.history[index];
      if (point) {
        return [
          { label: 'Hodnota', text: formatMoney(point.value) },
          { label: 'Investováno', text: formatMoney(point.invested) },
        ];
      }
      const month = data?.months[index - todayIndex - 1];
      if (!month) return [];
      return [
        { label: 'Optimistický (90 %)', text: formatMoney(month.optimistic.value), scenario: 'optimistic' },
        { label: 'Realistický (medián)', text: formatMoney(month.realistic.value), scenario: 'realistic' },
        { label: 'Pesimistický (10 %)', text: formatMoney(month.pessimistic.value), scenario: 'pessimistic' },
        { label: 'Investováno', text: formatMoney(month.invested) },
        { label: 'Pravděpodobnost ztráty', text: formatShare(month.lossProbability) },
      ];
    };
  });
  protected readonly formatCompact = formatCompact;
  protected readonly chartLabel = computed(
    () =>
      `Graf projekce: skutečná hodnota do dneška, tři scénáře a investovaná částka do ${formatDay(this.state.range().to)}`,
  );

  protected readonly scenario = signal<Scenario>('realistic');

  protected readonly depositOptions = depositOptions;
  protected readonly modelOptions = modelOptions;
  protected readonly scenarioOptions = scenarioOptions;
  protected readonly firstDay = firstDay;
  protected readonly formatDay = formatDay;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatShare = formatShare;
  protected readonly formatMonths = formatMonths;
  protected readonly selectionWithoutPrice = selectionWithoutPrice;

  protected readonly help = {
    pessimistic: 'Hodnota na konci období, pod kterou skončí 10 % simulací. Zisk je hodnota minus investovaná částka.',
    realistic: 'Medián simulací: polovina skončí na konci období výš, polovina níž.',
    optimistic: 'Hodnota na konci období, nad kterou skončí 10 % simulací.',
    invested: 'Dnešní investovaná částka plus vklady do konce období podle volby Další vklady.',
    loss: 'Podíl simulací, ve kterých je hodnota na konci období nižší než investovaná částka.',
    annualReturn: 'Střední roční výnos z měsíčních časově vážených výnosů celých měsíců historie.',
    volatility: 'Jak moc měsíční výnosy historie kolísají, přepočteno na rok.',
    priorVolatility:
      'Předpokládaná roční volatilita podle druhů aktiv výběru vážených dnešní hodnotou. Předpoklady druhů jsou v Nastavení › Předpoklady projekce.',
    prior:
      'Dlouhodobý roční výnos podle druhů aktiv výběru vážených dnešní hodnotou. Předpoklady druhů jsou v Nastavení › Předpoklady projekce.',
    weight:
      'Jak moc projekce věří historii: měsíce historie děleno (měsíce historie + měsíce předpokladu z Nastavení › Předpoklady projekce, výchozí 120). Zbytek připadne dlouhodobému předpokladu.',
    expected:
      'Vážený průměr ročního výnosu historie a dlouhodobého předpokladu podle váhy historie. Z něj projekce vychází.',
    trend: 'O kolik za rok rostou měsíční vklady podle přímky proložené vklady celých měsíců historie.',
  };

  /** The day of a row: the end of a year as its year on a phone. */
  protected yearEnd(day: string): boolean {
    return day.endsWith('-12-31');
  }
}
