import { Component, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';
import { getBenchmarkComparisonResource } from '../../api/generated';
import type { BenchmarkComparisonItem, BenchmarkItem } from '../../api/generated/model';
import { CopyLink } from '../../investments/copy-link';
import { PeriodPicker } from '../../investments/period-picker';
import { priceDownload } from '../../investments/price-download';
import { PriceDownloadAlerts } from '../../investments/price-download-alerts';
import { selectionWithoutPrice } from '../../investments/without-price';
import { Selection } from '../../investments/selection';
import { SelectionPicker } from '../../investments/selection-picker';
import { analysisDefinition } from '../../shell/navigation';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { ChipOption, Chips } from '../../ui/chips/chips';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatDay, formatMoney, formatMonth, formatPercent, formatPoints, formatSignedMoney } from '../../ui/format';
import { Help } from '../../ui/help/help';
import { Icon } from '../../ui/icon/icon';
import { PageHeader } from '../../ui/page-header/page-header';
import { Private } from '../../ui/private/private';
import { Spinner } from '../../ui/spinner/spinner';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { BenchmarkInfo, BenchmarkKey, benchmarkInfos, infoOf, maxBenchmarks } from './benchmarks';
import { ComparisonCharts } from './comparison-charts';
import { ComparisonState } from './comparison-state';
import { yearLabel } from './year-label';
import { NoTransactions } from '../../investments/no-transactions/no-transactions';

/** A row of the comparison over the period: the selection or a benchmark. */
export interface ComparisonRow {
  key: string;
  name: string;
  note: string;
  /** The class of the benchmark's colour; the selection has none. */
  tone?: string;
  /** Missing for a benchmark without a comparison. */
  figures?: {
    periodReturn: number;
    annualReturn?: number;
    /** The selection's return minus the benchmark's, annual where the period is longer than a year. */
    difference?: number;
    value: number;
    moneyWeighted?: number;
    valueDifference?: number;
  };
}

/** A calendar year: the selection's return and each benchmark's with the selection's return minus it. */
interface YearRow {
  label: string;
  selection: number;
  benchmarks: { key: string; name: string; tone: string; result?: { value: number; difference: number } }[];
}

const definitions = {
  difference:
    'Časově vážený výnos výběru minus výnos benchmarku za stejné období, v procentních bodech. U období delšího než rok ročně.',
  shadow:
    'Kolik by měl výběr ke konci období, kdyby jeho hodnota na začátku a každý vklad a výběr šly ve stejný den do benchmarku. Přesun přes hranici výběru se bere v tržní ceně dne.',
  moneyWeighted:
    'Míra (XIRR), při které hodnota na začátku, vklady a výběry ve svých dnech dají hodnotu ke konci období; u období delšího než rok ročně.',
  valueDifference: 'Hodnota výběru minus hodnota stínového portfolia ke konci období.',
};

/** The rows of the period: the selection, then the benchmarks by their return from the highest, one without data last. */
export function comparisonRows(item: BenchmarkComparisonItem, selectionNote: string): ComparisonRow[] {
  const period = item.period;
  const annual = period.timeWeightedReturnAnnual !== null;
  const selection: ComparisonRow = {
    key: 'selection',
    name: 'Výběr',
    note: selectionNote,
    figures: {
      periodReturn: period.timeWeightedReturn,
      annualReturn: period.timeWeightedReturnAnnual ?? undefined,
      value: item.value,
      moneyWeighted: (annual ? period.moneyWeightedReturnAnnual : period.moneyWeightedReturn) ?? undefined,
    },
  };
  const benchmarks = [...item.benchmarks].sort(
    (a, b) => (b.result?.return ?? Number.NEGATIVE_INFINITY) - (a.result?.return ?? Number.NEGATIVE_INFINITY),
  );
  return [selection, ...benchmarks.map((benchmark) => benchmarkRow(benchmark, annual))];
}

function benchmarkRow(benchmark: BenchmarkItem, annual: boolean): ComparisonRow {
  const info = infoOf(benchmark.benchmark);
  const result = benchmark.result;
  const ticker = info.source.split(' · ')[1] ?? '';
  if (!result) {
    const note = benchmark.firstDay ? `data od ${formatDay(benchmark.firstDay)}` : 'zatím bez dat';
    return { key: info.key, name: info.name, note, tone: info.tone };
  }
  return {
    key: info.key,
    name: info.name,
    note: ticker,
    tone: info.tone,
    figures: {
      periodReturn: result.return,
      annualReturn: result.returnAnnual ?? undefined,
      difference: (annual ? result.returnDifferenceAnnual : result.returnDifference) ?? undefined,
      value: result.shadowValue,
      moneyWeighted: (annual ? result.moneyWeightedReturnAnnual : result.moneyWeightedReturn) ?? undefined,
      valueDifference: result.valueDifference,
    },
  };
}

/** The selection against the chosen benchmarks: the returns, the shadow portfolios and the calendar years. */
@Component({
  selector: 'app-comparison',
  imports: [
    NoTransactions,
    Alert,
    BusyOverlay,
    Button,
    Card,
    Chips,
    ComparisonCharts,
    CopyLink,
    DataList,
    EmptyState,
    Help,
    Icon,
    PageHeader,
    PeriodPicker,
    PriceDownloadAlerts,
    Private,
    SelectionPicker,
    Spinner,
    Tooltip,
  ],
  templateUrl: './comparison.html',
  styleUrls: ['../../investments/board.css', './comparison.css'],
  providers: [Selection, ComparisonState],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Comparison {
  protected readonly selection = inject(Selection);
  protected readonly state = inject(ComparisonState);
  protected readonly accounts = this.selection.accounts;
  protected readonly definition = analysisDefinition('/comparison');
  protected readonly definitions = definitions;
  protected readonly maxBenchmarks = maxBenchmarks;

  protected readonly chipOptions: readonly ChipOption<BenchmarkKey>[] = benchmarkInfos.map((info) => ({
    value: info.key,
    label: info.name,
    icon: 'circle',
    tone: info.tone,
    dot: true,
  }));

  protected readonly comparison = getBenchmarkComparisonResource(this.state.params);
  /** The comparison shown; the last one stays while the next one loads. */
  protected readonly data = linkedSignal<
    { value?: BenchmarkComparisonItem; waiting: boolean },
    BenchmarkComparisonItem | undefined
  >({
    source: () => ({
      value: this.comparison.hasValue() ? this.comparison.value() : undefined,
      waiting: this.comparison.isLoading() || this.selection.rangeError() !== undefined,
    }),
    computation: (source, previous) => (source.waiting ? previous?.value : source.value),
  });
  protected readonly firstTransaction = computed(() => this.data()?.firstDay ?? undefined);
  protected readonly annual = computed(() => this.data()?.period.timeWeightedReturnAnnual !== null);
  protected readonly rows = computed(() => {
    const data = this.data();
    return data ? comparisonRows(data, this.selection.portfolioCount()) : [];
  });
  protected readonly years = computed<YearRow[]>(() => {
    const data = this.data();
    if (!data) return [];
    return data.years.map((year, index) => ({
      label: yearLabel(year),
      selection: year.return,
      benchmarks: data.benchmarks.map((benchmark) => {
        const info = infoOf(benchmark.benchmark);
        const result = benchmark.result?.years[index];
        return {
          key: info.key,
          name: info.name,
          tone: info.tone,
          result: result && { value: result.return, difference: result.difference },
        };
      }),
    }));
  });
  /** The benchmarks of the years' columns, in the order asked. */
  protected readonly yearColumns = computed(() =>
    (this.data()?.benchmarks ?? []).map((benchmark) => infoOf(benchmark.benchmark)),
  );
  protected readonly sources = computed(() => {
    const data = this.data();
    return (data?.benchmarks ?? []).map((benchmark) => {
      const info = infoOf(benchmark.benchmark);
      return { name: info.name, source: sourceText(info, benchmark.lastDay ?? undefined) };
    });
  });
  protected readonly priced = computed(() =>
    (this.data()?.benchmarks ?? []).some((benchmark) => infoOf(benchmark.benchmark).source.endsWith('EUR')),
  );

  protected readonly prices = priceDownload(() => {
    this.comparison.reload();
  });

  protected readonly selectionWithoutPrice = selectionWithoutPrice;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatPoints = formatPoints;

  constructor() {
    interval(60_000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.selection.refreshToday();
      });
  }
}

function sourceText(info: BenchmarkInfo, lastDay?: string): string {
  if (info.key === 'inflation' && lastDay)
    return `${info.source}, poslední ${formatMonth(lastDay).toLocaleLowerCase('cs')}`;
  return info.source;
}
