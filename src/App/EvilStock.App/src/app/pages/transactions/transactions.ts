import { Component, DestroyRef, computed, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import type { GetTransactionsParams, JournalGroup, TransactionListItem } from '../../api/generated/model';
import { CopyLink } from '../../investments/copy-link';
import { groupChips, groupLooks } from '../../investments/journal';
import { PeriodPicker } from '../../investments/period-picker';
import { Selection } from '../../investments/selection';
import { SelectionPicker } from '../../investments/selection-picker';
import { TransactionList } from '../../investments/transaction-list/transaction-list';
import { transactionPages } from '../../investments/transaction-pages';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Chips } from '../../ui/chips/chips';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatMoney, formatSignedMoney, plural } from '../../ui/format';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { PageHeader } from '../../ui/page-header/page-header';
import { Select } from '../../ui/select/select';
import { Sheet } from '../../ui/sheet/sheet';
import { Spinner } from '../../ui/spinner/spinner';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Switch } from '../../ui/switch/switch';
import { ListFilter, listFilterParams, readListFilter } from './filter';
import { noTransactions } from '../../investments/no-transactions';

const searchDelay = 300;

/** The transactions of the selection in the period, with their totals, filtered by kind, asset and text. */
@Component({
  selector: 'app-transactions',
  imports: [
    Alert,
    BusyOverlay,
    Button,
    Card,
    Chips,
    CopyLink,
    EmptyState,
    InputFrame,
    PageHeader,
    PeriodPicker,
    RouterLink,
    Select,
    SelectionPicker,
    Sheet,
    Spinner,
    StatTile,
    Switch,
    TransactionList,
  ],
  templateUrl: './transactions.html',
  styleUrls: ['../../investments/board.css', './transactions.css'],
  providers: [Selection],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Transactions {
  protected readonly noTransactions = noTransactions;
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly selection = inject(Selection);
  protected readonly accounts = this.selection.accounts;

  protected readonly filter = toSignal(this.route.queryParamMap.pipe(map(readListFilter)), { requireSync: true });
  private pendingFilter?: ListFilter;

  /** The query without its page; a change starts from the first page. */
  private readonly query = computed<GetTransactionsParams | undefined>(
    () => {
      const params = this.selection.params();
      if (!params) return undefined;
      const filter = this.filter();
      return {
        ...params,
        ...(filter.groups.size > 0 ? { groups: [...filter.groups] } : {}),
        ...(filter.asset ? { assetKey: filter.asset } : {}),
        ...(filter.search ? { search: filter.search } : {}),
        ...(filter.byDay ? { groupByDay: true } : {}),
      };
    },
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );
  private readonly pages = transactionPages(this.query);
  protected readonly list = this.pages.list;
  protected readonly data = this.pages.data;
  protected readonly items = this.pages.items;
  protected readonly loadingMore = this.pages.loadingMore;
  protected readonly reloading = this.pages.reloading;

  protected readonly chips = computed(() => groupChips(this.data()?.groups ?? []));
  protected readonly allCount = computed(() => this.data()?.groups.reduce((sum, group) => sum + group.count, 0));
  protected readonly checkedGroups = computed(() => this.filter().groups);

  protected readonly searchText = linkedSignal(() => this.filter().search ?? '');
  private searchTimer?: ReturnType<typeof setTimeout>;

  protected readonly filtersOpen = signal(false);
  /** The filters in the sheet on a phone that differ from their default. */
  protected readonly sheetFilters = computed(
    () => Number(this.filter().asset !== undefined) + Number(this.filter().byDay),
  );

  protected readonly firstTransaction = computed(() => {
    const data = this.data();
    return data && data.from < data.to ? data.from : undefined;
  });

  protected readonly groupLooks = groupLooks;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatCount = formatCount;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.searchTimer);
    });
  }

  protected count(count: number, one: string, few: string, many: string): string {
    return `${formatCount(count)} ${plural(count, one, few, many)}`;
  }

  protected groupCount(data: TransactionListItem, group: JournalGroup): number {
    return data.groups.find((item) => item.group === group)?.count ?? 0;
  }

  protected shown(total: number): string {
    return `Zobrazeno ${formatCount(this.items().length)} z ${formatCount(total)}`;
  }

  protected chooseGroups(groups: ReadonlySet<JournalGroup>): void {
    this.update({ groups });
  }

  protected chooseAsset(event: Event): void {
    if (!(event.target instanceof HTMLSelectElement)) return;
    this.update({ asset: event.target.value || undefined });
  }

  protected chooseByDay(byDay: boolean): void {
    this.update({ byDay });
  }

  protected search(event: Event): void {
    if (!(event.target instanceof HTMLInputElement)) return;
    const text = event.target.value;
    this.searchText.set(text);
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => {
      this.update({ search: text.trim() || undefined });
    }, searchDelay);
  }

  protected loadMore(): void {
    this.pages.loadMore();
  }

  /** A change made before the address took the previous one builds on it. */
  private update(changes: Partial<ListFilter>): void {
    const next = { ...(this.pendingFilter ?? this.filter()), ...changes };
    this.pendingFilter = next;
    void this.router
      .navigate([], {
        relativeTo: this.route,
        queryParams: listFilterParams(next),
        queryParamsHandling: 'merge',
        replaceUrl: true,
      })
      .finally(() => {
        if (this.pendingFilter === next) this.pendingFilter = undefined;
      });
  }
}
