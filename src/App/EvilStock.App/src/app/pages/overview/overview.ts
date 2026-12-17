import { CopyLink } from '../../investments/copy-link';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { firstValueFrom, interval } from 'rxjs';
import {
  PriceDownloadsService,
  getAssetHoldingsResource,
  getInvestmentHistoryResource,
  getPriceDownloadStateResource,
} from '../../api/generated';
import type { AssetHoldingItem, AssetHoldingsItem, InvestmentHistoryItem } from '../../api/generated/model';
import { AssetKind, Platform } from '../../api/generated/model';
import { AssetsTable } from '../../investments/assets-table/assets-table';
import { ChipOption, Chips } from '../../ui/chips/chips';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Sort } from '../../ui/data-list/sort';
import { EmptyState } from '../../ui/empty-state/empty-state';
import {
  formatAnnualPercent,
  formatCount,
  formatDateTime,
  formatDay,
  formatMoney,
  formatPercent,
  formatSignedMoney,
  formatTime,
  plural,
} from '../../ui/format';
import { PageHeader } from '../../ui/page-header/page-header';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Switch } from '../../ui/switch/switch';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Spinner } from '../../ui/spinner/spinner';
import { followPendingDownload } from '../import/pending-download';
import type { Mode } from '../../investments/filter';
import { PeriodPicker } from '../../investments/period-picker';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { SelectionPicker } from '../../investments/selection-picker';
import { pragueDay } from '../../ui/calendar/day';
import { Period } from '../../investments/period';
import { Holding, HoldingsTable, isStaleDay } from './holdings-table';
import { Selection, untaggedId, untaggedName } from '../../investments/selection';
import { platformNames } from '../../investments/selection-tree';
import { ValueCard } from './value-card';

const periodNames: Record<Period, string> = {
  start: 'od začátku',
  year: 'letos',
  months12: 'za 12 měsíců',
  months3: 'za 3 měsíce',
  month: 'za měsíc',
  custom: 'za období',
};

/** A portfolio worth nothing in whole crowns. */
const isEmpty = (holding: Holding) => Math.round(holding.value) === 0;

const defaultSort: Sort = { column: 'value', direction: 'descending' };

/** The kinds of assets the table filters by. */
type AssetGroup = 'securities' | 'crypto' | 'cash';

const assetGroups: Record<AssetKind, AssetGroup> = {
  [AssetKind.Stock]: 'securities',
  [AssetKind.Fund]: 'securities',
  [AssetKind.Crypto]: 'crypto',
  [AssetKind.Currency]: 'cash',
};

const assetGroupChips: readonly ChipOption<AssetGroup>[] = [
  { value: 'securities', label: 'Akcie a ETF', icon: 'chart-candle' },
  { value: 'crypto', label: 'Krypto', icon: 'coin' },
  { value: 'cash', label: 'Hotovost', icon: 'wallet' },
];

/** An asset of which no piece is held. */
const isSold = (asset: AssetHoldingItem) => Math.abs(asset.quantity) < 1e-9;

interface StaleAccount {
  text: string;
  link: string;
}

const sourceLinks: Record<Platform, string> = {
  [Platform.Portu]: '/import/portu',
  [Platform.Trading212]: '/import/trading-212',
  [Platform.Revolut]: '/import/revolut',
  [Platform.Trezor]: '/import/trezor',
  [Platform.Ibi]: '/import/employee-shares',
};

@Component({
  selector: 'app-overview',
  imports: [
    Alert,
    AssetsTable,
    Chips,
    CopyLink,
    BusyOverlay,
    Button,
    Card,
    EmptyState,
    HoldingsTable,
    PeriodPicker,
    Tooltip,
    SelectionPicker,
    PageHeader,
    RouterLink,
    Segmented,
    Spinner,
    StatTile,
    Switch,
    ValueCard,
  ],
  templateUrl: './overview.html',
  styleUrls: ['../../investments/board.css', './overview.css'],
  providers: [Selection],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Overview {
  private readonly downloads = inject(PriceDownloadsService);
  protected readonly selection = inject(Selection);
  protected readonly accounts = this.selection.accounts;
  protected readonly tree = this.selection.tree;
  protected readonly mode = this.selection.mode;
  protected readonly period = this.selection.period;

  protected readonly history = getInvestmentHistoryResource(this.selection.params);
  /** The history with the mode it was asked for; the last one stays while the next one loads or the range is invalid. */
  private readonly shown = linkedSignal<
    { value?: InvestmentHistoryItem; waiting: boolean; mode: Mode },
    { history: InvestmentHistoryItem; mode: Mode } | undefined
  >({
    source: () => ({
      value: this.history.hasValue() ? this.history.value() : undefined,
      waiting: this.history.isLoading() || this.selection.rangeError() !== undefined,
      mode: this.mode(),
    }),
    computation: (source, previous) => {
      if (source.waiting) return previous?.value;
      return source.value && { history: source.value, mode: source.mode };
    },
  });
  protected readonly data = computed(() => this.shown()?.history);
  /** The selection's first transaction; a selection with none up to its last day starts on that day instead. */
  protected readonly firstTransaction = computed(() => {
    const total = this.data()?.total;
    return total && total.from < total.to ? total.from : undefined;
  });
  /** The mode of the table, which shows the last history while the next one loads. */
  protected readonly tableMode = computed(() => this.shown()?.mode ?? this.mode());
  /** Sorted by value after each change of the mode. */
  protected readonly sort = linkedSignal({ source: this.tableMode, computation: () => defaultSort });
  protected readonly tagHoldings = computed(() =>
    (this.data()?.tags ?? []).map((tag): Holding => ({
      ...tag,
      id: tag.tagId ?? untaggedId,
      name: tag.name ?? untaggedName,
    })),
  );
  protected readonly hideEmpty = signal(true);
  private readonly allPortfolios = computed(() =>
    (this.data()?.portfolios ?? []).map((portfolio): Holding => ({
      ...portfolio,
      id: portfolio.portfolioId,
      where: `${platformNames[portfolio.platform]} · ${portfolio.account}`,
    })),
  );
  protected readonly emptyCount = computed(() => this.allPortfolios().filter(isEmpty).length);
  protected readonly portfolioHoldings = computed(() =>
    this.hideEmpty() ? this.allPortfolios().filter((holding) => !isEmpty(holding)) : this.allPortfolios(),
  );
  protected readonly portfolioCount = computed(() => {
    const all = this.allPortfolios().length;
    const selected = plural(all, 'vybraného portfolia', 'vybraných portfolií', 'vybraných portfolií');
    const shown = this.portfolioHoldings().length;
    return shown === all
      ? `${formatCount(all)} ${plural(all, 'vybrané portfolio', 'vybraná portfolia', 'vybraných portfolií')}`
      : `${formatCount(shown)} z ${formatCount(all)} ${selected}`;
  });
  protected readonly lastDay = computed(() => this.data()?.days.at(-1));

  /** The table switch: the tags or portfolios, by the mode, or the assets. */
  protected readonly tableOptions = computed<SegmentedOption<'groups' | 'assets'>[]>(() => [
    this.tableMode() === 'tags'
      ? { value: 'groups', label: 'Štítky', icon: 'tags' }
      : { value: 'groups', label: 'Portfolia', icon: 'folders' },
    { value: 'assets', label: 'Aktiva', icon: 'coins' },
  ]);
  protected readonly holdings = getAssetHoldingsResource(
    computed(() => (this.selection.assets() ? this.selection.params() : undefined)),
  );
  /** The assets; the last ones stay while the next ones load. */
  protected readonly assetData = linkedSignal<AssetHoldingsItem | undefined, AssetHoldingsItem | undefined>({
    source: () => (this.holdings.hasValue() ? this.holdings.value() : undefined),
    computation: (value, previous) => value ?? previous?.value,
  });
  protected readonly allAssets = computed(() => this.assetData()?.assets ?? []);
  protected readonly hideSold = signal(true);
  protected readonly soldCount = computed(() => this.allAssets().filter(isSold).length);
  protected readonly assetKinds = signal<ReadonlySet<AssetGroup>>(new Set());
  protected readonly assetSort = signal<Sort>(defaultSort);
  protected readonly assetKindChips = computed(() =>
    assetGroupChips.map((chip) => ({
      ...chip,
      count: this.allAssets().filter((asset) => assetGroups[asset.kind] === chip.value).length,
    })),
  );
  protected readonly shownAssets = computed(() => {
    const kinds = this.assetKinds();
    return this.allAssets().filter(
      (asset) => !(this.hideSold() && isSold(asset)) && (kinds.size === 0 || kinds.has(assetGroups[asset.kind])),
    );
  });
  protected readonly assetCount = computed(() => {
    const count = this.shownAssets().length;
    return `${formatCount(count)} ${plural(count, 'aktivum', 'aktiva', 'aktiv')}, nákupní cena jako vážený průměr`;
  });
  /** The last day of the history shown, which staleness is judged against. */
  protected readonly shownTo = computed(() => this.data()?.period.to ?? this.selection.to());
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

  /** When today's prices are from; a period that ends before today has none. */
  protected pricesNote(history: InvestmentHistoryItem): string | undefined {
    if (history.period.to !== this.selection.today()) return undefined;
    if (!history.pricesAsOf) return 'ceny se zatím nestáhly';
    const pricesAsOf = new Date(history.pricesAsOf);
    return pragueDay(pricesAsOf) === this.selection.today()
      ? `ceny z ${formatTime(history.pricesAsOf)}`
      : `ceny z ${formatDateTime(pricesAsOf)}`;
  }

  /** One warning per account whose data is stale, with the way to its source. */
  protected staleAccounts(history: InvestmentHistoryItem): StaleAccount[] {
    const accounts = new Map<string, StaleAccount>();
    for (const portfolio of history.portfolios) {
      if (portfolio.dataAsOf && isStaleDay(portfolio.dataAsOf, history.period.to))
        accounts.set(`${portfolio.platform}:${portfolio.account}`, {
          text: `${platformNames[portfolio.platform]} · ${portfolio.account} má data jen k ${formatDay(portfolio.dataAsOf)}.`,
          link: sourceLinks[portfolio.platform],
        });
    }
    return [...accounts.values()];
  }

  protected assetsWithoutPrice(history: InvestmentHistoryItem): string {
    const count = new Set(history.assetsWithoutPrice.map((asset) => asset.symbol)).size;
    return `${formatCount(count)} ${plural(count, 'aktivum nemá', 'aktiva nemají', 'aktiv nemá')} cenu.`;
  }

  protected unpairedTransfers(count: number): string {
    return `${formatCount(count)} ${plural(count, 'nespárovaný přesun', 'nespárované přesuny', 'nespárovaných přesunů')} ve výběru.`;
  }
}
