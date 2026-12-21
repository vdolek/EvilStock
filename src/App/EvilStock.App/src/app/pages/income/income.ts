import { Component, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';
import { getIncomeResource } from '../../api/generated';
import type { IncomeItem } from '../../api/generated/model';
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
import { formatCount, formatMoney, formatPercent, formatShare, formatTenths, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { PageHeader } from '../../ui/page-header/page-header';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Spinner } from '../../ui/spinner/spinner';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { IncomeState, KindFilter, kindFilters } from './income-state';
import { IncomeChart } from './income-chart';
import { IncomeTable } from './income-table';
import { NoTransactions } from '../../investments/no-transactions/no-transactions';

export const incomeHelp = {
  lastYear: 'Čisté příjmy za 12 měsíců končících posledním dnem období. Meziroční změna je proti 12 měsícům před nimi.',
  yield:
    'Příjmy za posledních 12 měsíců dělené průměrnou hodnotou výběru za stejnou dobu. Říká, kolik procent majetku ročně vyplácí.',
  forecast:
    'Dividendy: výplata na kus za posledních 12 měsíců krát dnešní počet kusů, ve stejných měsících jako loni. Úroky: poslední měsíc stále dokola. Staking: průměr posledních 3 měsíců. Nepočítá s nákupy, prodeji ani změnou sazeb.',
};

/** The months of the range as `za 59,6 měsíce`; a part of a month makes the plural of few. */
export function monthsText(count: number): string {
  const rounded = Math.round(count * 10) / 10;
  const word = Number.isInteger(rounded) ? plural(rounded, 'měsíc', 'měsíce', 'měsíců') : 'měsíce';
  return `za ${formatTenths(rounded)} ${word}`;
}

/** The dividends, interest and staking rewards of the selection by month and by asset, with a forecast. */
@Component({
  selector: 'app-income',
  imports: [
    NoTransactions,
    Alert,
    BusyOverlay,
    Button,
    Card,
    CopyLink,
    EmptyState,
    Icon,
    IncomeChart,
    IncomeTable,
    PageHeader,
    PeriodPicker,
    PriceDownloadAlerts,
    Segmented,
    SelectionPicker,
    Spinner,
    StatTile,
    Tooltip,
  ],
  templateUrl: './income.html',
  styleUrls: ['../../investments/board.css', './income.css'],
  providers: [Selection, IncomeState],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Income {
  protected readonly selection = inject(Selection);
  protected readonly state = inject(IncomeState);
  protected readonly accounts = this.selection.accounts;
  protected readonly definition = analysisDefinition('/income');
  protected readonly help = incomeHelp;

  protected readonly kindOptions: readonly SegmentedOption<KindFilter>[] = [
    { value: 'all', label: 'Vše' },
    { value: 'dividends', label: 'Dividendy' },
    { value: 'interest', label: 'Úroky' },
    { value: 'staking', label: 'Staking' },
  ];

  protected readonly income = getIncomeResource(this.state.params);
  /** The income shown; the last one stays while the next one loads. */
  protected readonly data = linkedSignal<{ value?: IncomeItem; waiting: boolean }, IncomeItem | undefined>({
    source: () => ({
      value: this.income.hasValue() ? this.income.value() : undefined,
      waiting: this.income.isLoading() || this.selection.rangeError() !== undefined,
    }),
    computation: (source, previous) => (source.waiting ? previous?.value : source.value),
  });
  protected readonly firstTransaction = computed(() => this.data()?.firstDay ?? undefined);
  protected readonly rows = computed(() => {
    const rows = this.data()?.rows ?? [];
    const kind = this.state.kind();
    return kind === 'all' ? rows : rows.filter((row) => row.kind === kindFilters[kind]);
  });

  protected readonly prices = priceDownload(() => {
    this.income.reload();
  });

  protected readonly formatCount = formatCount;
  protected readonly formatMoney = formatMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatShare = formatShare;
  protected readonly monthsText = monthsText;

  constructor() {
    interval(60_000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.selection.refreshToday();
      });
  }
}
