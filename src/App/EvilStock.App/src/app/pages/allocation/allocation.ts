import { Component, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';
import { getAllocationResource } from '../../api/generated';
import type { AllocationItem } from '../../api/generated/model';
import { CopyLink } from '../../investments/copy-link';
import { PeriodPicker } from '../../investments/period-picker';
import { priceDownload } from '../../investments/price-download';
import { PriceDownloadAlerts } from '../../investments/price-download-alerts';
import { Selection } from '../../investments/selection';
import { SelectionPicker } from '../../investments/selection-picker';
import { analysisDefinition } from '../../shell/navigation';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { EmptyState } from '../../ui/empty-state/empty-state';
import type { IconName } from '../../ui/icon/icons';
import { PageHeader } from '../../ui/page-header/page-header';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Select } from '../../ui/select/select';
import { Spinner } from '../../ui/spinner/spinner';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { AllocationState, SplitBy } from './allocation-state';
import { BreakdownCard } from './breakdown-card';
import { CurrencyEffectCard } from './currency-effect-card';
import { HistoryCard } from './history-card';
import { breakdown } from './parts';
import { NoTransactions } from '../../investments/no-transactions/no-transactions';

const splitOptions: readonly (SegmentedOption<SplitBy> & { icon: IconName })[] = [
  { value: 'kind', label: 'Druh aktiva', icon: 'category' },
  { value: 'currency', label: 'Měna', icon: 'currency' },
  { value: 'platform', label: 'Platforma', icon: 'building-bank' },
  { value: 'account', label: 'Účet', icon: 'wallet' },
  { value: 'tag', label: 'Štítek', icon: 'tags' },
  { value: 'portfolio', label: 'Portfolio', icon: 'folders' },
  { value: 'asset', label: 'Aktivum', icon: 'coin' },
];

/** How the value of the selection splits by kind, currency, platform, account, tag, portfolio or asset. */
@Component({
  selector: 'app-allocation',
  imports: [
    NoTransactions,
    Alert,
    BreakdownCard,
    BusyOverlay,
    Button,
    Card,
    CopyLink,
    CurrencyEffectCard,
    EmptyState,
    HistoryCard,
    PageHeader,
    PeriodPicker,
    PriceDownloadAlerts,
    Segmented,
    Select,
    SelectionPicker,
    Spinner,
    Tooltip,
  ],
  templateUrl: './allocation.html',
  styleUrls: ['../../investments/board.css', './allocation.css'],
  providers: [Selection, AllocationState],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Allocation {
  protected readonly selection = inject(Selection);
  protected readonly state = inject(AllocationState);
  protected readonly accounts = this.selection.accounts;
  protected readonly definition = analysisDefinition('/allocation');
  protected readonly splitOptions = splitOptions;

  protected readonly allocation = getAllocationResource(this.state.params);
  /** The allocation with the split it was asked for; the last one stays while the next one loads. */
  private readonly shown = linkedSignal<
    { value?: AllocationItem; waiting: boolean; by: SplitBy },
    { item: AllocationItem; by: SplitBy } | undefined
  >({
    source: () => ({
      value: this.allocation.hasValue() ? this.allocation.value() : undefined,
      waiting: this.allocation.isLoading() || this.selection.rangeError() !== undefined,
      by: this.state.by(),
    }),
    computation: (source, previous) => {
      if (source.waiting) return previous?.value;
      return source.value && { item: source.value, by: source.by };
    },
  });
  protected readonly data = computed(() => this.shown()?.item);
  protected readonly firstTransaction = computed(() => this.data()?.firstDay ?? undefined);
  protected readonly breakdown = computed(() => {
    const shown = this.shown();
    if (!shown) return undefined;
    return breakdown(shown.item, {
      by: shown.by,
      names: this.selection.names(),
      selection: this.selection.linkParams(),
      portfolios: (ids) => this.selection.pageParams('portfolios', new Set(ids)),
    });
  });
  protected readonly shownBy = computed(() => this.shown()?.by);

  protected readonly prices = priceDownload(() => {
    this.allocation.reload();
  });

  constructor() {
    interval(60_000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.selection.refreshToday();
      });
  }

  protected chooseSplit(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    const known = splitOptions.find((option) => option.value === value);
    if (known) this.state.chooseSplit(known.value);
  }
}
