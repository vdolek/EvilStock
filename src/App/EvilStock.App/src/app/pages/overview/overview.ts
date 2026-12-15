import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { firstValueFrom, interval } from 'rxjs';
import {
  PriceDownloadsService,
  getInvestmentHistoryResource,
  getPriceDownloadStateResource,
} from '../../api/generated';
import type { InvestmentHistoryItem, InvestmentPortfolioItem, InvestmentTagItem } from '../../api/generated/model';
import { Platform } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { Sort, SortValue, sortRows } from '../../ui/data-list/sort';
import { SortHeader } from '../../ui/data-list/sort-header';
import { SortOption, SortSelect } from '../../ui/data-list/sort-select';
import { EmptyState } from '../../ui/empty-state/empty-state';
import {
  formatAnnualPercent,
  formatCompact,
  formatCount,
  formatDateTime,
  formatDay,
  formatMoney,
  formatPercent,
  formatSignedMoney,
  formatTime,
  plural,
} from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { ChartSeries, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { PageHeader } from '../../ui/page-header/page-header';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Trend } from '../../ui/trend/trend';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Private } from '../../ui/private/private';
import { Spinner } from '../../ui/spinner/spinner';
import { followPendingDownload } from '../import/pending-download';
import { ConfirmedTransfers } from './confirmed-transfers';
import type { Mode } from './filter';
import { OverviewFilter } from './overview-filter';
import { Period, daysBetween, pragueDay } from './period';
import { Selection, untaggedName } from './selection';
import { platformNames } from './selection-tree';
import { UnpairedTransfers } from './unpaired-transfers';

const periodNames: Record<Period, string> = {
  start: 'od začátku',
  year: 'letos',
  months12: 'za 12 měsíců',
  months3: 'za 3 měsíce',
  month: 'za měsíc',
  custom: 'za období',
};

const defaultSort: Sort = { column: 'value', direction: 'descending' };

const portfolioSortValues: Record<string, (portfolio: InvestmentPortfolioItem) => SortValue> = {
  name: (portfolio) => portfolio.name,
  value: (portfolio) => portfolio.value,
  invested: (portfolio) => portfolio.invested,
  profit: (portfolio) => portfolio.profit,
  return: (portfolio) => portfolio.timeWeightedReturn,
  dataAsOf: (portfolio) => portfolio.dataAsOf,
};

const tagSortValues: Record<string, (tag: InvestmentTagItem) => SortValue> = {
  name: (tag) => tag.name ?? untaggedName,
  value: (tag) => tag.value,
  invested: (tag) => tag.invested,
  profit: (tag) => tag.profit,
  return: (tag) => tag.timeWeightedReturn,
  dataAsOf: (tag) => tag.dataAsOf,
};

/** An account's data older than this many days before the end day is stale. */
const staleDays = 7;

@Component({
  selector: 'app-overview',
  imports: [
    Alert,
    BusyOverlay,
    Button,
    Card,
    ConfirmedTransfers,
    DataList,
    EmptyState,
    Icon,
    LineChart,
    OverviewFilter,
    PageHeader,
    Private,
    RouterLink,
    SortHeader,
    SortSelect,
    Spinner,
    StatTile,
    Trend,
    UnpairedTransfers,
  ],
  templateUrl: './overview.html',
  styleUrl: './overview.css',
  providers: [Selection],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Overview {
  private readonly downloads = inject(PriceDownloadsService);
  protected readonly selection = inject(Selection);
  protected readonly accounts = this.selection.accounts;
  protected readonly tree = this.selection.tree;
  protected readonly checked = this.selection.checked;
  protected readonly mode = this.selection.mode;
  protected readonly period = this.selection.period;
  protected readonly rangeError = this.selection.rangeError;

  protected readonly history = getInvestmentHistoryResource(this.selection.params);
  /** The last history while the next one of the same mode loads. */
  protected readonly data = linkedSignal<
    { value?: InvestmentHistoryItem; loading: boolean; mode: Mode },
    InvestmentHistoryItem | undefined
  >({
    source: () => ({
      value: this.history.hasValue() ? this.history.value() : undefined,
      loading: this.history.isLoading(),
      mode: this.mode(),
    }),
    computation: (source, previous) => {
      if (!source.loading) return source.value;
      return previous?.source.mode === source.mode ? (source.value ?? previous.value) : undefined;
    },
  });
  /** Sorted by value after each change of the mode. */
  protected readonly sort = linkedSignal({ source: this.mode, computation: () => defaultSort });
  protected readonly tagRows = computed(() => {
    const tags = this.data()?.tags ?? [];
    const sort = this.sort();
    return sortRows(tags, sort.direction, tagSortValues[sort.column] ?? tagSortValues['value']);
  });
  protected readonly portfolioRows = computed(() => {
    const portfolios = this.data()?.portfolios ?? [];
    const sort = this.sort();
    return sortRows(portfolios, sort.direction, portfolioSortValues[sort.column] ?? portfolioSortValues['value']);
  });
  protected readonly sortOptions = computed<SortOption[]>(() => [
    { column: 'value', label: 'Hodnota', first: 'descending' },
    { column: 'invested', label: 'Investováno', first: 'descending' },
    { column: 'profit', label: 'Zisk celkem', first: 'descending' },
    { column: 'return', label: `Výnos ${this.periodName()}`, first: 'descending' },
    { column: 'dataAsOf', label: 'Data k', first: 'ascending' },
    { column: 'name', label: this.mode() === 'tags' ? 'Štítek' : 'Portfolio', first: 'ascending' },
  ]);
  protected readonly lastDay = computed(() => this.data()?.days.at(-1));
  protected readonly chartDays = computed(() => this.data()?.days.map((day) => day.day) ?? []);
  protected readonly chartSeries = computed<ChartSeries[]>(() => {
    const days = this.data()?.days ?? [];
    return [
      { name: 'Hodnota', kind: 'area', values: days.map((day) => day.value) },
      { name: 'Investováno', kind: 'step', values: days.map((day) => day.invested) },
    ];
  });
  protected readonly chartTooltip = computed(() => {
    const days = this.data()?.days ?? [];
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
  protected readonly downloading = signal(false);
  private readonly priceState = getPriceDownloadStateResource();
  /** A download of newly imported data; the history reloads once it ends. */
  protected readonly pricesPending = followPendingDownload(
    this.priceState,
    (value) => value.pending,
    () => {
      this.history.reload();
    },
  ).pending;
  protected readonly downloadOutcome = signal<'skipped' | 'failed' | undefined>(undefined);
  protected readonly expanded = signal(false);

  protected readonly periodName = computed(() => periodNames[this.period()]);

  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatDay = formatDay;
  protected readonly formatCompact = formatCompact;
  protected readonly platformName = (platform: Platform) => platformNames[platform];

  constructor() {
    interval(60_000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.selection.refreshToday();
      });
  }

  protected async downloadPrices(): Promise<void> {
    this.downloading.set(true);
    this.downloadOutcome.set(undefined);
    try {
      const item = await firstValueFrom(this.downloads.createPriceDownload());
      if (item.skipped) this.downloadOutcome.set('skipped');
      this.history.reload();
    } catch {
      this.downloadOutcome.set('failed');
    } finally {
      this.downloading.set(false);
    }
  }

  /** The end of the second line of a return tile: the annual return from the start when there is one. */
  protected sinceStart(plain: number | null, annual: number | null): string {
    if (annual !== null) return formatAnnualPercent(annual);
    return plain === null ? '–' : formatPercent(plain);
  }

  protected percentOrDash(value: number | null): string {
    return value === null ? '–' : formatPercent(value);
  }

  protected pricesNote(history: InvestmentHistoryItem): string {
    if (this.selection.to() !== this.selection.today()) return `Ke dni ${formatDay(this.selection.to())}`;
    if (!history.pricesAsOf) return 'Ceny se zatím nestáhly';
    const pricesAsOf = new Date(history.pricesAsOf);
    return pragueDay(pricesAsOf) === this.selection.today()
      ? `Dnešní ceny z ${formatTime(history.pricesAsOf)}`
      : `Ceny z ${formatDateTime(pricesAsOf)}`;
  }

  protected isStale(row: { dataAsOf?: string | null }): boolean {
    return !!row.dataAsOf && daysBetween(row.dataAsOf, this.selection.to()) > staleDays;
  }

  protected tagName(tag: InvestmentTagItem): string {
    return tag.name ?? untaggedName;
  }

  /** One line per account whose data is stale. */
  protected staleAccounts(history: InvestmentHistoryItem): string[] {
    const accounts = new Map<string, string>();
    for (const portfolio of history.portfolios) {
      if (portfolio.dataAsOf && this.isStale(portfolio))
        accounts.set(
          `${portfolio.platform}:${portfolio.account}`,
          `${platformNames[portfolio.platform]} · ${portfolio.account} má data jen k ${formatDay(portfolio.dataAsOf)}.`,
        );
    }
    return [...accounts.values()];
  }

  protected assetsWithoutPrice(history: InvestmentHistoryItem): string {
    const count = new Set(history.assetsWithoutPrice.map((asset) => asset.symbol)).size;
    return `${formatCount(count)} ${plural(count, 'aktivum nemá', 'aktiva nemají', 'aktiv nemá')} cenu.`;
  }
}
