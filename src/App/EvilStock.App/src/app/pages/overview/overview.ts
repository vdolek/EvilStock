import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import {
  PriceDownloadsService,
  getInvestmentHistoryResource,
  getPriceDownloadStateResource,
  listAccountsResource,
} from '../../api/generated';
import type {
  GetInvestmentHistoryParams,
  InvestmentHistoryItem,
  InvestmentPortfolioItem,
} from '../../api/generated/model';
import { Platform } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { CheckTree, leafIds } from '../../ui/check-tree/check-tree';
import { DataList } from '../../ui/data-list/data-list';
import { Sort, SortValue, sortRows } from '../../ui/data-list/sort';
import { SortHeader } from '../../ui/data-list/sort-header';
import { SortOption, SortSelect } from '../../ui/data-list/sort-select';
import { DateInput } from '../../ui/date-input/date-input';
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
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Sheet } from '../../ui/sheet/sheet';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Trend } from '../../ui/trend/trend';
import { followPendingDownload } from '../data/pending-download';
import { ConfirmedTransfers } from './confirmed-transfers';
import { Period, daysBetween, firstDay, periodRange, pragueDay } from './period';
import { platformNames, selectionTree } from './selection-tree';
import { UnpairedTransfers } from './unpaired-transfers';

const periodNames: Record<Period, string> = {
  start: 'od začátku',
  year: 'letos',
  months12: 'za 12 měsíců',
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

/** An account's data older than this many days before the end day is stale. */
const staleDays = 7;

@Component({
  selector: 'app-overview',
  imports: [
    Alert,
    Button,
    Card,
    CheckTree,
    ConfirmedTransfers,
    DataList,
    DateInput,
    EmptyState,
    Icon,
    LineChart,
    PageHeader,
    RouterLink,
    Segmented,
    Sheet,
    SortHeader,
    SortSelect,
    StatTile,
    Trend,
    UnpairedTransfers,
  ],
  templateUrl: './overview.html',
  styleUrl: './overview.css',
})
export class Overview {
  private readonly downloads = inject(PriceDownloadsService);

  protected readonly today = pragueDay(new Date());
  protected readonly emptySet: ReadonlySet<string> = new Set();
  protected readonly firstDay = firstDay;
  protected readonly periods: readonly SegmentedOption<Period>[] = [
    { value: 'start', label: 'Od začátku' },
    { value: 'year', label: 'Letos' },
    { value: 'months12', label: '12 měsíců' },
    { value: 'month', label: 'Měsíc' },
    { value: 'custom', label: 'Vlastní' },
  ];

  protected readonly accounts = listAccountsResource();
  protected readonly tree = computed(() => selectionTree(this.accounts.hasValue() ? this.accounts.value() : []));
  private readonly allIds = computed(() => leafIds(this.tree()));

  /** Unchecked portfolios, so a new portfolio starts checked. */
  private readonly excluded = signal<ReadonlySet<string>>(new Set());
  protected readonly checked = computed<ReadonlySet<string>>(
    () => new Set(this.allIds().filter((id) => !this.excluded().has(id))),
  );
  /** On a phone the sheet edits a draft, which applies on confirming. */
  protected readonly sheetOpen = signal(false);
  protected readonly draft = signal<ReadonlySet<string>>(new Set());
  protected readonly treeChecked = computed(() => (this.sheetOpen() ? this.draft() : this.checked()));

  protected readonly period = signal<Period>('start');
  protected readonly to = signal(this.today);
  protected readonly customFrom = signal(`${this.today.slice(0, 4)}-01-01`);

  protected readonly rangeError = computed(() => {
    const to = this.to();
    if (!to || to < firstDay || to > this.today) return 'Zadejte den mezi 1. 1. 2000 a dneškem.';
    if (this.period() !== 'custom') return undefined;
    const from = this.customFrom();
    if (!from || from < firstDay) return 'Zadejte den Od od 1. 1. 2000.';
    return from > to ? 'Den Od musí být nejpozději v den Do.' : undefined;
  });

  private readonly params = computed<GetInvestmentHistoryParams | undefined>(() => {
    const checked = this.checked();
    if (checked.size === 0 || this.rangeError()) return undefined;
    const range = periodRange(this.period(), this.to(), this.customFrom());
    const all = checked.size === this.allIds().length;
    return { ...range, ...(all ? {} : { portfolioIds: [...checked] }) };
  });

  protected readonly history = getInvestmentHistoryResource(this.params);
  /** The last history while the next one loads. */
  protected readonly data = linkedSignal<
    { value?: InvestmentHistoryItem; loading: boolean },
    InvestmentHistoryItem | undefined
  >({
    source: () => ({
      value: this.history.hasValue() ? this.history.value() : undefined,
      loading: this.history.isLoading(),
    }),
    computation: (source, previous) => source.value ?? (source.loading ? previous?.value : undefined),
  });
  protected readonly sort = signal(defaultSort);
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
    { column: 'name', label: 'Název', first: 'ascending' },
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

  protected readonly selectionSummary = computed(() => {
    const total = this.allIds().length;
    const count = this.checked().size;
    if (count === total) return 'vše';
    return count === 0 ? 'nic' : `${formatCount(count)} z ${formatCount(total)}`;
  });
  protected readonly portfolioCount = computed(() => {
    const count = this.checked().size;
    return `${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`;
  });
  protected readonly periodName = computed(() => periodNames[this.period()]);

  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatDay = formatDay;
  protected readonly formatCompact = formatCompact;
  protected readonly platformName = (platform: Platform) => platformNames[platform];

  /** A custom period starts where the period before it started. */
  protected choosePeriod(period: Period): void {
    if (period === 'custom' && this.period() !== 'custom') {
      const from = periodRange(this.period(), this.to(), this.customFrom()).from ?? this.data()?.period.from;
      if (from) this.customFrom.set(from);
    }
    this.period.set(period);
  }

  protected openSheet(): void {
    this.draft.set(this.checked());
    this.sheetOpen.set(true);
  }

  protected select(checked: ReadonlySet<string>): void {
    if (this.sheetOpen()) this.draft.set(checked);
    else this.apply(checked);
  }

  protected apply(checked: ReadonlySet<string>): void {
    this.excluded.set(new Set(this.allIds().filter((id) => !checked.has(id))));
    this.sheetOpen.set(false);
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
    if (this.to() !== this.today) return `Ke dni ${formatDay(this.to())}`;
    if (!history.pricesAsOf) return 'Ceny se zatím nestáhly';
    const pricesAsOf = new Date(history.pricesAsOf);
    return pragueDay(pricesAsOf) === this.today
      ? `Dnešní ceny z ${formatTime(history.pricesAsOf)}`
      : `Ceny z ${formatDateTime(pricesAsOf)}`;
  }

  protected isStale(portfolio: InvestmentPortfolioItem): boolean {
    return !!portfolio.dataAsOf && daysBetween(portfolio.dataAsOf, this.to()) > staleDays;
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
