import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { getAssetDetailResource } from '../../api/generated';
import type { AssetDetailItem, AssetHoldingItem, AssetPortfolioItem, AssetTradeItem } from '../../api/generated/model';
import { AssetKind, JournalKind } from '../../api/generated/model';
import { assetKindNames, unrealizedShare } from '../../investments/assets-table/assets-table';
import { CopyLink } from '../../investments/copy-link';
import { kindLooks } from '../../investments/journal';
import { PeriodPicker } from '../../investments/period-picker';
import { zoomBackLabels } from '../../investments/period';
import { BackTrail } from '../../investments/back-trail';
import { priceDownload } from '../../investments/price-download';
import { PriceDownloadAlerts } from '../../investments/price-download-alerts';
import { Selection } from '../../investments/selection';
import { TransactionCard } from '../../investments/transaction-card/transaction-card';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import {
  formatCompact,
  formatCount,
  formatDay,
  formatMoney,
  formatPercent,
  formatQuantity,
  formatUnitPrice,
  formatShare,
  formatSignedMoney,
  plural,
} from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import type { IconName } from '../../ui/icon/icons';
import { ChartPoint, ChartSeries, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { PageHeader } from '../../ui/page-header/page-header';
import { Private } from '../../ui/private/private';
import { Quantity } from '../../ui/quantity/quantity';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Spinner } from '../../ui/spinner/spinner';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Trend } from '../../ui/trend/trend';
import { ChartLegend, LegendItem } from '../../ui/chart-legend/chart-legend';

type AssetView = 'price' | 'value' | 'profit';

const viewOptions: readonly SegmentedOption<AssetView>[] = [
  { value: 'price', label: 'Cena', icon: 'zoom-money', tone: 'value' },
  { value: 'value', label: 'Hodnota', icon: 'chart-area-line', tone: 'value' },
  { value: 'profit', label: 'Zisk', icon: 'chart-line', tone: 'profit' },
];

const chartLabels: Record<AssetView, string> = {
  price: 'Graf ceny kusu s průměrnou nákupní cenou a obchody',
  value: 'Graf hodnoty držených kusů',
  profit: 'Graf zisku od začátku období',
};

const kindIcons: Record<AssetKind, IconName> = {
  [AssetKind.Stock]: 'chart-candle',
  [AssetKind.Fund]: 'chart-candle',
  [AssetKind.Crypto]: 'coin',
  [AssetKind.Currency]: 'cash-banknote',
};

/** A piece count with the asset's symbol: `0,084 BTC`. */
function pieces(quantity: number, symbol: string): string {
  return `${formatQuantity(quantity)} ${symbol}`;
}

/** A price of one piece that may be missing. */
function unitPrice(value: number | null | undefined): string {
  return value === null || value === undefined ? '–' : formatUnitPrice(value);
}

/** An amount that may be missing. */
function money(value: number | null | undefined): string {
  return value === null || value === undefined ? '–' : formatMoney(value);
}

/** A signed amount that may be missing. */
function signed(value: number | null | undefined): string {
  return value === null || value === undefined ? '–' : formatSignedMoney(value);
}

/** One asset in the selection and period the user came with: its chart, tiles, portfolios and transactions. */
@Component({
  selector: 'app-asset',
  imports: [
    ChartLegend,
    LegendItem,
    Alert,
    BusyOverlay,
    Button,
    Card,
    CopyLink,
    DataList,
    EmptyState,
    Icon,
    LineChart,
    PageHeader,
    PeriodPicker,
    PriceDownloadAlerts,
    Private,
    Quantity,
    RouterLink,
    Segmented,
    Spinner,
    StatTile,
    Tooltip,
    TransactionCard,
    Trend,
  ],
  templateUrl: './asset.html',
  styleUrls: ['../../investments/board.css', './asset.css'],
  providers: [Selection],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Asset {
  protected readonly selection = inject(Selection);
  protected readonly trail = inject(BackTrail);
  /** The asset's key from the address. */
  readonly key = input.required<string>();

  protected readonly detail = getAssetDetailResource(this.key, this.selection.params);
  protected readonly prices = priceDownload(() => {
    this.detail.reload();
  });
  /** The last detail of this asset, kept while the next one loads. */
  protected readonly data = linkedSignal<AssetDetailItem | undefined, AssetDetailItem | undefined>({
    source: () => (this.detail.hasValue() ? this.detail.value() : undefined),
    computation: (value, previous) => {
      const kept = previous?.value;
      return value ?? (kept?.holding.key === this.key() ? kept : undefined);
    },
  });
  protected readonly notFound = computed(() => {
    const error = this.detail.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly view = signal<AssetView>('price');
  protected readonly viewOptions = viewOptions;

  protected readonly days = computed(() => this.data()?.days.map((day) => day.day) ?? []);
  protected readonly series = computed<ChartSeries[]>(() => {
    const days = this.data()?.days ?? [];
    switch (this.view()) {
      case 'price':
        return [
          { name: 'Cena', kind: 'area', values: days.map((day) => day.price ?? null) },
          { name: 'Průměrná nákupní cena', kind: 'step', values: days.map((day) => day.averageCost ?? null) },
        ];
      case 'value':
        return [{ name: 'Hodnota', kind: 'area', tone: 'value', values: days.map((day) => day.value ?? null) }];
      case 'profit':
        return [{ name: 'Zisk', kind: 'area', tone: 'profit', values: days.map((day) => day.profit ?? null) }];
    }
  });
  /** The buys and sales on the price; the other views show them in the day's popup only. */
  protected readonly points = computed<ChartPoint[] | undefined>(() => {
    const data = this.data();
    if (!data || this.view() !== 'price') return undefined;
    const index = new Map(data.days.map((day, at) => [day.day, at]));
    return data.trades.flatMap((trade) => {
      const at = index.get(trade.day);
      return at === undefined ? [] : [{ index: at, value: trade.price, up: trade.kind === JournalKind.Buy }];
    });
  });
  protected readonly strip = computed(() => ({
    name: 'Kusy',
    values: this.data()?.days.map((day) => day.quantity) ?? [],
  }));
  protected readonly tooltip = computed(() => {
    const data = this.data();
    const view = this.view();
    const symbol = data?.holding.symbol ?? '';
    const trades = new Map<string, AssetTradeItem[]>();
    for (const trade of data?.trades ?? []) trades.set(trade.day, [...(trades.get(trade.day) ?? []), trade]);
    return (index: number): ChartTooltipRow[] => {
      const day = data?.days[index];
      if (!day) return [];
      const rows: ChartTooltipRow[] =
        view === 'price'
          ? [
              { label: 'Cena', text: unitPrice(day.price) },
              { label: 'Průměrná nákupní cena', text: unitPrice(day.averageCost) },
            ]
          : view === 'value'
            ? [{ label: 'Hodnota', text: money(day.value) }]
            : [{ label: 'Zisk', text: signed(day.profit), trend: day.profit ?? 0 }];
      rows.push({ label: 'Kusy', text: pieces(day.quantity, symbol) });
      for (const trade of trades.get(day.day) ?? []) {
        rows.push({
          label: `${kindLooks[trade.kind].label} · ${this.selection.names().ofId(trade.portfolioId)?.name ?? trade.portfolio}`,
          text: `${trade.kind === JournalKind.Buy ? '+' : '−'}${pieces(trade.quantity, symbol)} za ${formatUnitPrice(trade.price)}`,
        });
        if (trade.realized !== null && trade.realized !== undefined)
          rows.push({ label: 'Realizovaný zisk', text: formatSignedMoney(trade.realized), trend: trade.realized });
      }
      return rows;
    };
  });
  /** The price at the end of the period and its change over it. */
  protected readonly priceChange = computed(() => {
    const days = this.data()?.days ?? [];
    const first = days.find((day) => day.price !== null && day.price !== undefined)?.price;
    const last = days.at(-1)?.price;
    return first && last !== null && last !== undefined ? last / first - 1 : undefined;
  });

  protected readonly crumbs = computed(() => [
    { label: 'Přehled', link: '/', queryParams: this.selection.linkParams() },
    { label: 'Aktiva', link: '/', queryParams: { ...this.selection.linkParams(), table: 'assets' } },
  ]);
  protected readonly allParams = computed(() => ({ ...this.selection.linkParams(), asset: this.key() }));
  protected readonly transactionQuery = computed(() => {
    const params = this.selection.params();
    return params && { ...params, assetKey: this.key() };
  });

  protected readonly sales = computed(
    () => this.data()?.trades.filter((trade) => trade.kind === JournalKind.Sell).length ?? 0,
  );

  protected readonly kindNames = assetKindNames;
  protected readonly chartLabels = chartLabels;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly unitPrice = unitPrice;
  protected readonly unrealizedShare = unrealizedShare;
  protected readonly formatCompact = formatCompact;
  protected readonly zoomBackLabels = zoomBackLabels;
  protected readonly formatDay = formatDay;
  protected readonly pieces = pieces;
  protected readonly money = money;
  protected readonly signed = signed;
  protected readonly kindIcons = kindIcons;

  /** The portfolio of a row unfolded from an asset. */
  protected partName(part: AssetPortfolioItem): string {
    return this.selection.names().portfolio(part.platform, part.account, part.name).short;
  }

  protected subtitle(data: AssetDetailItem): string {
    const count = data.holding.portfolios.length;
    const where = count === 0 ? 'mimo vybraná portfolia' : this.portfolioCount(count);
    return `${data.holding.symbol} · ${assetKindNames[data.holding.kind]} · ${where}`;
  }

  protected share(data: AssetDetailItem): string {
    const value = data.holding.value;
    return value && data.selectionValue > 0 ? `${formatShare(value / data.selectionValue)} výběru` : '';
  }

  protected salesText(count: number): string {
    return `z ${formatCount(count)} ${plural(count, 'prodeje', 'prodejů', 'prodejů')} za období`;
  }

  protected portfolioCount(count: number): string {
    return `ve ${formatCount(count)} ${plural(count, 'portfoliu', 'portfoliích', 'portfoliích')}`;
  }

  protected unrealizedPart(holding: AssetHoldingItem): string {
    const part = unrealizedShare(holding);
    return part === undefined ? '' : `${formatPercent(part)} z držených kusů`;
  }
}
