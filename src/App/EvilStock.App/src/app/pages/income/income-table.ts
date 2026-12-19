import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Params } from '@angular/router';
import { IncomeKind } from '../../api/generated/model';
import type { IncomeRowItem } from '../../api/generated/model';
import { Selection } from '../../investments/selection';
import { DataList } from '../../ui/data-list/data-list';
import { Sort, SortValue, sortRows } from '../../ui/data-list/sort';
import { SortHeader } from '../../ui/data-list/sort-header';
import { SortOption, SortSelect } from '../../ui/data-list/sort-select';
import { formatCount, formatDay, formatMoney, formatShare, plural } from '../../ui/format';
import { Help } from '../../ui/help/help';
import { Private } from '../../ui/private/private';
import { Share } from '../../ui/share/share';

export const incomeKindNames: Record<IncomeKind, string> = {
  [IncomeKind.Dividend]: 'Dividenda',
  [IncomeKind.Interest]: 'Úrok',
  [IncomeKind.Staking]: 'Staking',
};

const sortValues: Record<string, (row: IncomeRowItem) => SortValue> = {
  name: (row) => row.symbol ?? '',
  kind: (row) => incomeKindNames[row.kind],
  payouts: (row) => row.payouts,
  tax: (row) => row.withheldTax,
  net: (row) => row.net,
  last: (row) => row.lastDay,
  yieldOnCost: (row) => row.yieldOnCost,
  forecast: (row) => row.forecast,
};

/** What the payouts column counts. */
const payoutsHelp =
  'Počet dní, kdy přišla výplata. Výplaty jednoho dne do více portfolií se počítají jednou; Transakce je počítají každou zvlášť.';

export const yieldOnCostHelp = 'Příjmy aktiva za posledních 12 měsíců dělené jeho pořizovací cenou (yield on cost).';

/** The sums of the rows shown. */
export interface IncomeTotals {
  payouts: number;
  withheldTax: number;
  net: number;
  /** Missing without a forecast. */
  forecast?: number;
}

export function incomeTotals(rows: readonly IncomeRowItem[], forecast: boolean): IncomeTotals {
  return {
    payouts: rows.reduce((sum, row) => sum + row.payouts, 0),
    withheldTax: rows.reduce((sum, row) => sum + row.withheldTax, 0),
    net: rows.reduce((sum, row) => sum + row.net, 0),
    forecast: forecast ? rows.reduce((sum, row) => sum + (row.forecast ?? 0), 0) : undefined,
  };
}

/** The income by asset: a row for each kind and asset across the selected portfolios, sortable, with its total. */
@Component({
  selector: 'app-income-table',
  imports: [DataList, Help, Private, RouterLink, Share, SortHeader, SortSelect],
  templateUrl: './income-table.html',
  styleUrl: './income-table.css',
})
export class IncomeTable {
  private readonly selection = inject(Selection);

  readonly rows = input.required<readonly IncomeRowItem[]>();
  /** Whether the income has a forecast; without one its column shows a dash. */
  readonly forecast = input.required<boolean>();
  /** The selection and period an asset's detail opens with. */
  readonly linkParams = input<Params>();

  protected readonly sort = signal<Sort>({ column: 'net', direction: 'descending' });
  protected readonly sorted = computed(() => {
    const sort = this.sort();
    return sortRows(this.rows(), sort.direction, sortValues[sort.column] ?? sortValues['net']);
  });
  protected readonly totals = computed(() => incomeTotals(this.rows(), this.forecast()));
  protected readonly sortOptions: SortOption[] = [
    { column: 'net', label: 'Čistě', first: 'descending' },
    { column: 'payouts', label: 'Dny výplat', first: 'descending' },
    { column: 'tax', label: 'Srážková daň', first: 'descending' },
    { column: 'last', label: 'Poslední výplata', first: 'descending' },
    { column: 'yieldOnCost', label: 'Výnos z nákupu', first: 'descending' },
    { column: 'forecast', label: 'Odhad 12 m.', first: 'descending' },
    { column: 'name', label: 'Aktivum', first: 'ascending' },
  ];

  protected readonly kindNames = incomeKindNames;
  protected readonly yieldOnCostHelp = yieldOnCostHelp;
  protected readonly payoutsHelp = payoutsHelp;
  protected readonly formatCount = formatCount;
  protected readonly formatDay = formatDay;
  protected readonly formatMoney = formatMoney;
  protected readonly formatShare = formatShare;

  /** Whether the row leads to the asset's detail; interest and a row without an asset do not. */
  protected linked(row: IncomeRowItem): boolean {
    return this.linkParams() !== undefined && row.kind !== IncomeKind.Interest && !!row.assetKey;
  }

  protected share(row: IncomeRowItem): number {
    const net = this.totals().net;
    return net > 0 ? row.net / net : 0;
  }

  protected title(row: IncomeRowItem): string {
    return row.symbol ?? 'Bez aktiva';
  }

  /** Where the income comes from: the portfolio, or how many there are. */
  protected where(row: IncomeRowItem): string {
    const prefix = row.assetKey ? '' : 'Úprava srážkové daně · ';
    const count = row.portfolios.length;
    if (count === 0) return prefix.slice(0, -3);
    if (count === 1) {
      const only = row.portfolios[0];
      return prefix + this.selection.names().portfolio(only.platform, only.account, only.name).short;
    }
    return `${prefix}${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`;
  }

  protected payouts(count: number): string {
    return `${formatCount(count)} ${plural(count, 'den výplaty', 'dny výplat', 'dnů výplat')}`;
  }
}
