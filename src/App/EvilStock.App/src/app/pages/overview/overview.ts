import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { firstValueFrom, interval } from 'rxjs';
import {
  PriceDownloadsService,
  getInvestmentHistoryResource,
  getPriceDownloadStateResource,
  listAccountsResource,
  listTagsResource,
} from '../../api/generated';
import type {
  GetInvestmentHistoryParams,
  InvestmentHistoryItem,
  InvestmentPortfolioItem,
  InvestmentTagItem,
} from '../../api/generated/model';
import { Platform } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { CheckTree, CheckTreeNode, leafIds } from '../../ui/check-tree/check-tree';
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
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Private } from '../../ui/private/private';
import { Spinner } from '../../ui/spinner/spinner';
import { followPendingDownload } from '../import/pending-download';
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

type Mode = 'tags' | 'portfolios';

/** The check of the portfolios without a tag in the tag list. */
const untaggedId = 'untagged';
const untaggedName = 'Bez štítku';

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
    CheckTree,
    ConfirmedTransfers,
    DataList,
    DateInput,
    EmptyState,
    Icon,
    LineChart,
    PageHeader,
    Private,
    RouterLink,
    Segmented,
    Sheet,
    SortHeader,
    SortSelect,
    Spinner,
    StatTile,
    Trend,
    UnpairedTransfers,
  ],
  templateUrl: './overview.html',
  styleUrl: './overview.css',
  host: { '(document:visibilitychange)': 'refreshToday()' },
})
export class Overview {
  private readonly downloads = inject(PriceDownloadsService);

  /** Today in Prague, kept current. */
  protected readonly today = signal(pragueDay(new Date()));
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
  private readonly checkedPortfolios = computed<ReadonlySet<string>>(
    () => new Set(this.allIds().filter((id) => !this.excluded().has(id))),
  );

  protected readonly tags = listTagsResource();
  private readonly tagList = computed(() => (this.tags.hasValue() ? this.tags.value() : []));
  private readonly untaggedIds = computed(() => {
    const tagged = new Set(this.tagList().flatMap((tag) => tag.portfolioIds));
    return this.allIds().filter((id) => !tagged.has(id));
  });
  protected readonly tagNodes = computed<CheckTreeNode[]>(() => [
    ...this.tagList().map((tag) => ({ id: tag.id, label: tag.name, icon: 'tag' as const })),
    ...(this.untaggedIds().length > 0 ? [{ id: untaggedId, label: untaggedName, icon: 'tag-off' as const }] : []),
  ]);
  private readonly allTagIds = computed(() => leafIds(this.tagNodes()));
  /** Unchecked tags, so a new tag starts checked. */
  private readonly excludedTags = signal<ReadonlySet<string>>(new Set());
  private readonly checkedTags = computed<ReadonlySet<string>>(
    () => new Set(this.allTagIds().filter((id) => !this.excludedTags().has(id))),
  );

  /** The overview starts by tags when there is one. */
  protected readonly mode = linkedSignal<Mode>(() => (this.tagList().length > 0 ? 'tags' : 'portfolios'));
  protected readonly modes: readonly SegmentedOption<Mode>[] = [
    { value: 'tags', label: 'Štítky' },
    { value: 'portfolios', label: 'Portfolia' },
  ];
  /** The checked tags or portfolios, by the mode. */
  protected readonly checked = computed(() => (this.mode() === 'tags' ? this.checkedTags() : this.checkedPortfolios()));
  /** The portfolios the checked tags or portfolios select. */
  private readonly selectedPortfolios = computed<ReadonlySet<string>>(() => {
    if (this.mode() === 'portfolios') return this.checkedPortfolios();
    const checked = this.checkedTags();
    const known = new Set(this.allIds());
    const tagged = this.tagList()
      .filter((tag) => checked.has(tag.id))
      .flatMap((tag) => tag.portfolioIds.filter((id) => known.has(id)));
    return new Set([...tagged, ...(checked.has(untaggedId) ? this.untaggedIds() : [])]);
  });
  /** On a phone the sheet edits a draft, which applies on confirming. */
  protected readonly sheetOpen = signal(false);
  protected readonly draft = signal<ReadonlySet<string>>(new Set());
  protected readonly draftMode = signal<Mode>('tags');
  protected readonly treeChecked = computed(() => (this.sheetOpen() ? this.draft() : this.checked()));
  /** The mode the selection shows: on a phone the sheet's draft. */
  protected readonly selectionMode = computed(() => (this.sheetOpen() ? this.draftMode() : this.mode()));
  protected readonly hasTags = computed(() => this.tagList().length > 0);

  protected readonly period = signal<Period>('start');
  protected readonly to = signal(this.today());
  protected readonly customFrom = signal(`${this.today().slice(0, 4)}-01-01`);

  protected readonly rangeError = computed(() => {
    const to = this.to();
    if (!to || to < firstDay || to > this.today()) return 'Zadejte den mezi 1. 1. 2000 a dneškem.';
    if (this.period() !== 'custom') return undefined;
    const from = this.customFrom();
    if (!from || from < firstDay) return 'Zadejte den Od od 1. 1. 2000.';
    return from > to ? 'Den Od musí být nejpozději v den Do.' : undefined;
  });

  private readonly params = computed<GetInvestmentHistoryParams | undefined>(() => {
    const checked = this.checked();
    const tagsKnown = this.tags.hasValue() || this.tags.error() !== undefined;
    if (checked.size === 0 || this.rangeError() || !tagsKnown) return undefined;
    const range = periodRange(this.period(), this.to(), this.customFrom());
    if (this.mode() === 'tags')
      return { ...range, tagIds: [...checked].filter((id) => id !== untaggedId), untagged: checked.has(untaggedId) };
    const all = checked.size === this.allIds().length;
    return { ...range, ...(all ? {} : { portfolioIds: [...checked] }) };
  });

  protected readonly history = getInvestmentHistoryResource(this.params);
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
  protected readonly sort = signal(defaultSort);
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

  protected readonly selectionSummary = computed(() => {
    const byTags = this.mode() === 'tags';
    const total = byTags ? this.allTagIds().length : this.allIds().length;
    const count = this.checked().size;
    const tagWord = byTags ? ` ${plural(total, 'štítku', 'štítků', 'štítků')}` : '';
    if (count === total)
      return byTags ? `vše, ${formatCount(total)} ${plural(total, 'štítek', 'štítky', 'štítků')}` : 'vše';
    return count === 0 ? 'nic' : `${formatCount(count)} z ${formatCount(total)}${tagWord}`;
  });
  protected readonly portfolioCount = computed(() => {
    const count = this.selectedPortfolios().size;
    return `${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`;
  });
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
        this.refreshToday();
      });
  }

  /** On a new day, a "Ke dni" left on the old today moves to it. */
  protected refreshToday(): void {
    const today = pragueDay(new Date());
    if (today === this.today()) return;
    if (this.to() === this.today()) this.to.set(today);
    this.today.set(today);
  }

  /** A custom period starts where the period before it started. */
  protected choosePeriod(period: Period): void {
    if (period === 'custom' && this.period() !== 'custom') {
      const from = periodRange(this.period(), this.to(), this.customFrom()).from ?? this.data()?.period.from;
      if (from) this.customFrom.set(from);
    }
    this.period.set(period);
  }

  protected chooseMode(mode: Mode): void {
    if (this.sheetOpen()) {
      this.draftMode.set(mode);
      this.draft.set(mode === 'tags' ? this.checkedTags() : this.checkedPortfolios());
    } else this.commitMode(mode);
  }

  private commitMode(mode: Mode): void {
    if (mode === this.mode()) return;
    this.mode.set(mode);
    this.sort.set(defaultSort);
  }

  protected openSheet(): void {
    this.draftMode.set(this.mode());
    this.draft.set(this.checked());
    this.sheetOpen.set(true);
  }

  protected select(checked: ReadonlySet<string>): void {
    if (this.sheetOpen()) this.draft.set(checked);
    else this.apply(checked);
  }

  protected apply(checked: ReadonlySet<string>): void {
    const mode = this.selectionMode();
    this.commitMode(mode);
    if (mode === 'tags') this.excludedTags.set(new Set(this.allTagIds().filter((id) => !checked.has(id))));
    else this.excluded.set(new Set(this.allIds().filter((id) => !checked.has(id))));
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
    if (this.to() !== this.today()) return `Ke dni ${formatDay(this.to())}`;
    if (!history.pricesAsOf) return 'Ceny se zatím nestáhly';
    const pricesAsOf = new Date(history.pricesAsOf);
    return pragueDay(pricesAsOf) === this.today()
      ? `Dnešní ceny z ${formatTime(history.pricesAsOf)}`
      : `Ceny z ${formatDateTime(pricesAsOf)}`;
  }

  protected isStale(row: { dataAsOf?: string | null }): boolean {
    return !!row.dataAsOf && daysBetween(row.dataAsOf, this.to()) > staleDays;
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
