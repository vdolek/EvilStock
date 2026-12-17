import { Component, computed, inject, input, model } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DataList } from '../../ui/data-list/data-list';
import { Sort, SortValue, sortRows } from '../../ui/data-list/sort';
import { SortHeader } from '../../ui/data-list/sort-header';
import { SortOption, SortSelect } from '../../ui/data-list/sort-select';
import { formatDay, formatMoney, formatPercent, formatSignedMoney } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { Share } from '../../ui/share/share';
import { Trend } from '../../ui/trend/trend';
import { InvestmentLinks } from '../investment-links';
import { daysBetween } from '../period';

/** A row of the overview's table: a portfolio or a tag. */
export interface Holding {
  readonly id: string;
  readonly name: string;
  /** The platform and account of a portfolio. */
  readonly where?: string;
  readonly value: number;
  readonly invested: number;
  readonly profit: number;
  readonly timeWeightedReturn: number;
  readonly dataAsOf?: string | null;
}

/** An account's data older than this many days before the end day is stale. */
const staleDays = 7;

/** Whether data as of a day are stale on the end day. */
export function isStaleDay(dataAsOf: string | null | undefined, to: string): boolean {
  return !!dataAsOf && daysBetween(dataAsOf, to) > staleDays;
}

/** The total profit as a part of the net invested amount; none where nothing stays invested. */
export function profitShare(holding: Holding): number | undefined {
  return holding.invested > 0 ? holding.profit / holding.invested : undefined;
}

const sortValues: Record<string, (holding: Holding) => SortValue> = {
  name: (holding) => holding.name,
  value: (holding) => holding.value,
  invested: (holding) => holding.invested,
  profit: (holding) => holding.profit,
  profitShare: (holding) => profitShare(holding),
  return: (holding) => holding.timeWeightedReturn,
  dataAsOf: (holding) => holding.dataAsOf,
};

/** The sortable table of the overview's portfolios or tags, each with its share of the selection's value. */
@Component({
  selector: 'app-holdings-table',
  imports: [DataList, Icon, Private, RouterLink, Share, SortHeader, SortSelect, Trend],
  templateUrl: './holdings-table.html',
  styleUrl: './holdings-table.css',
})
export class HoldingsTable {
  readonly holdings = input.required<readonly Holding[]>();
  /** The column of names and the table's name: `Portfolio` and `Portfolia`, `Štítek` and `Štítky`. */
  readonly nameHeading = input.required<string>();
  readonly label = input.required<string>();
  readonly periodName = input.required<string>();
  /** The selection's value, the whole of each share. */
  readonly total = input.required<number>();
  /** The end day, against which data are stale. */
  readonly to = input.required<string>();
  readonly sort = model.required<Sort>();
  /** The address under which each row's detail lies by its id; none leaves the rows without a link. */
  readonly linkBase = input<string>();

  protected readonly links = inject(InvestmentLinks);
  protected readonly profitShare = profitShare;

  protected readonly rows = computed(() => {
    const sort = this.sort();
    return sortRows(this.holdings(), sort.direction, sortValues[sort.column] ?? sortValues['value']);
  });
  protected readonly sortOptions = computed<SortOption[]>(() => [
    { column: 'value', label: 'Hodnota', first: 'descending' },
    { column: 'invested', label: 'Investováno', first: 'descending' },
    { column: 'profit', label: 'Zisk celkem (Kč)', first: 'descending' },
    { column: 'profitShare', label: 'Zisk celkem %', first: 'descending' },
    { column: 'return', label: `Výnos ${this.periodName()}`, first: 'descending' },
    { column: 'dataAsOf', label: 'Data k', first: 'ascending' },
    { column: 'name', label: this.nameHeading(), first: 'ascending' },
  ]);

  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatDay = formatDay;

  protected share(holding: Holding): number {
    return this.total() > 0 ? holding.value / this.total() : 0;
  }

  protected isStale(holding: Holding): boolean {
    return isStaleDay(holding.dataAsOf, this.to());
  }
}
