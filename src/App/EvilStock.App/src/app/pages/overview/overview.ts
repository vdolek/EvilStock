import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { firstValueFrom, interval } from 'rxjs';
import {
  PriceDownloadsService,
  getInvestmentHistoryResource,
  getPriceDownloadStateResource,
} from '../../api/generated';
import type { InvestmentHistoryItem } from '../../api/generated/model';
import { AssetsCard } from '../../investments/assets-card/assets-card';
import { CopyLink } from '../../investments/copy-link';
import type { Mode, TableView } from '../../investments/filter';
import { HistorySummary } from '../../investments/history-summary/history-summary';
import { Holding, HoldingsTable } from '../../investments/holdings-table/holdings-table';
import { periodNames } from '../../investments/period';
import { PeriodPicker } from '../../investments/period-picker';
import { Selection, untaggedId, untaggedName } from '../../investments/selection';
import { SelectionPicker } from '../../investments/selection-picker';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Sort } from '../../ui/data-list/sort';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, plural } from '../../ui/format';
import { PageHeader } from '../../ui/page-header/page-header';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Spinner } from '../../ui/spinner/spinner';
import { Switch } from '../../ui/switch/switch';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { followPendingDownload } from '../import/pending-download';

/** A portfolio worth nothing in whole crowns. */
const isEmpty = (holding: Holding) => Math.round(holding.value) === 0;

const defaultSort: Sort = { column: 'value', direction: 'descending' };

@Component({
  selector: 'app-overview',
  imports: [
    Alert,
    AssetsCard,
    BusyOverlay,
    Button,
    Card,
    CopyLink,
    EmptyState,
    HistorySummary,
    HoldingsTable,
    PageHeader,
    PeriodPicker,
    RouterLink,
    Segmented,
    SelectionPicker,
    Spinner,
    Switch,
    Tooltip,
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
  /** The table by the mode of the history shown, which the next history keeps while it loads. */
  protected readonly tableView = computed<TableView>(() => {
    const table = this.selection.table();
    return table === 'portfolios' && this.tableMode() !== 'tags' ? 'groups' : table;
  });
  /** Sorted by value after each change of the mode or the table. */
  protected readonly sort = linkedSignal({
    source: () => `${this.tableMode()} ${this.tableView()}`,
    computation: () => defaultSort,
  });
  protected readonly tagHoldings = computed(() =>
    (this.data()?.tags ?? []).map((tag): Holding => ({
      ...tag,
      id: tag.tagId ?? untaggedId,
      name: tag.name ?? untaggedName,
    })),
  );
  protected readonly hideEmpty = signal(true);
  private readonly allPortfolios = computed(() =>
    (this.data()?.portfolios ?? []).map((portfolio): Holding => {
      const shown = this.selection.names().portfolio(portfolio.platform, portfolio.account, portfolio.name);
      return { ...portfolio, id: portfolio.portfolioId, name: shown.name, where: shown.where };
    }),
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

  /** The table switch: the tags, the portfolios and the assets; the portfolio mode has no tags. */
  protected readonly tableOptions = computed<SegmentedOption<TableView>[]>(() => {
    const assets: SegmentedOption<TableView> = { value: 'assets', label: 'Aktiva', icon: 'coins' };
    return this.tableMode() === 'tags'
      ? [
          { value: 'groups', label: 'Štítky', icon: 'tags' },
          { value: 'portfolios', label: 'Portfolia', icon: 'folders' },
          assets,
        ]
      : [{ value: 'groups', label: 'Portfolia', icon: 'folders' }, assets];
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

  protected readonly periodName = computed(() => periodNames[this.period()]);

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
}
