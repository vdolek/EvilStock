import { Component, DestroyRef, ElementRef, afterNextRender, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AssetKind, JournalKind } from '../../api/generated/model';
import type { TransactionItem, TransactionMonthItem } from '../../api/generated/model';
import {
  formatCount,
  formatCurrency,
  formatCurrencyUnitPrice,
  formatMoney,
  formatMonth,
  formatShortDay,
  formatSignedMoney,
  formatUnitPrice,
  plural,
} from '../../ui/format';
import { Button } from '../../ui/button/button';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { Quantity } from '../../ui/quantity/quantity';
import { Trend } from '../../ui/trend/trend';
import { InvestmentLinks } from '../investment-links';
import { PortfolioName } from '../names';
import { Selection } from '../selection';
import { groupLooks, isCash, kindLooks } from '../journal';

interface Month {
  key: string;
  title: string;
  count: string;
  totals: readonly MonthTotal[];
  items: TransactionItem[];
}

interface MonthTotal {
  label: string;
  look: (typeof groupLooks)[keyof typeof groupLooks];
  amount: string;
}

/** In CSS pixels; under it the price moves under the pieces. */
const narrowWidth = 896;

/** The kinds whose pieces come into the portfolio and those whose pieces leave it. */
const incoming = new Set<JournalKind>([
  JournalKind.Buy,
  JournalKind.Deposit,
  JournalKind.Reward,
  JournalKind.StakingReward,
  JournalKind.Vesting,
  JournalKind.Exchange,
]);
const outgoing = new Set<JournalKind>([JournalKind.Sell, JournalKind.Withdrawal, JournalKind.Fee]);
const income = new Set<JournalKind>([
  JournalKind.Dividend,
  JournalKind.CapitalReturn,
  JournalKind.Interest,
  JournalKind.Reward,
  JournalKind.StakingReward,
]);

/**
 * The transactions by month, the newest first, each month with its count and totals. On a phone a row is a card: the
 * kind and the asset, the portfolio, the day, the pieces and the price, and the amount on the right.
 */
@Component({
  selector: 'app-transaction-list',
  imports: [Button, Icon, Private, Quantity, RouterLink, Trend],
  templateUrl: './transaction-list.html',
  styleUrls: ['./transaction-list.css', './transaction-list-mobile.css'],
})
export class TransactionList {
  readonly items = input.required<readonly TransactionItem[]>();
  /** The totals of every month the items fall in. */
  readonly months = input.required<readonly TransactionMonthItem[]>();
  readonly label = input('Transakce');
  readonly showAsset = input(true);
  readonly showPortfolio = input(true);

  protected readonly links = inject(InvestmentLinks);
  private readonly selection = inject(Selection);

  /** The row's portfolio as shown; a transfer names both sides with their accounts or platforms. */
  protected portfolioOf(item: TransactionItem): PortfolioName {
    return this.selection.names().portfolio(item.platform, item.account, item.portfolio);
  }

  protected otherOf(item: TransactionItem): string {
    const other = item.otherPortfolioId ? this.selection.names().ofId(item.otherPortfolioId) : undefined;
    return other?.short ?? item.otherPortfolio ?? '';
  }
  protected readonly currency = AssetKind.Currency;

  protected readonly kindLooks = kindLooks;
  protected readonly isCash = isCash;
  protected readonly formatShortDay = formatShortDay;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatCurrency = formatCurrency;
  protected readonly formatUnitPrice = formatUnitPrice;

  protected readonly groups = computed<Month[]>(() => {
    const totals = new Map(this.months().map((month) => [month.month.slice(0, 7), month]));
    const months: Month[] = [];
    for (const item of this.items()) {
      const key = item.day.slice(0, 7);
      const last = months.at(-1);
      if (last?.key === key) {
        last.items.push(item);
        continue;
      }
      const month = totals.get(key);
      months.push({
        key,
        title: formatMonth(item.day),
        count: month ? transactionCount(month.count) : '',
        totals: month ? monthTotals(month) : [],
        items: [item],
      });
    }
    return months;
  });

  /** A narrow list shows the price under the pieces instead of in a column of its own. */
  protected readonly narrow = signal(false);

  protected readonly columns = computed(
    () => 5 + Number(!this.narrow()) + Number(this.showAsset()) + Number(this.showPortfolio()),
  );

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      if (typeof ResizeObserver === 'undefined') return;
      const observer = new ResizeObserver(() => {
        this.narrow.set(host.clientWidth < narrowWidth);
      });
      observer.observe(host);
      destroyRef.onDestroy(() => {
        observer.disconnect();
      });
    });
  }

  /** The sign of the direction of the pieces. */
  protected sign(item: TransactionItem): string {
    return incoming.has(item.kind) ? '+' : outgoing.has(item.kind) ? '−' : '';
  }

  /** The price of one piece in its own currency where it is not crowns. */
  protected foreignPrice(item: TransactionItem): string | undefined {
    return item.currencyPrice != null && item.currency && item.currency !== 'CZK'
      ? formatCurrencyUnitPrice(item.currencyPrice, item.currency)
      : undefined;
  }

  /** The cash in its own currency where it is not crowns. */
  protected foreign(value: number | null | undefined, item: TransactionItem): string | undefined {
    return value != null && item.currency && item.currency !== 'CZK'
      ? formatCurrency(Math.abs(value), item.currency)
      : undefined;
  }

  /** A transfer and a gain show no sign of their own. */
  protected amount(item: TransactionItem): string {
    return item.kind === JournalKind.Transfer ? formatMoney(item.amount) : formatSignedMoney(item.amount);
  }

  protected amountTone(item: TransactionItem): string {
    if (income.has(item.kind)) return 'gain';
    return item.kind === JournalKind.Fee ? 'loss' : '';
  }
}

function transactionCount(count: number): string {
  return `${formatCount(count)} ${plural(count, 'transakce', 'transakce', 'transakcí')}`;
}

function monthTotals(month: TransactionMonthItem): MonthTotal[] {
  const totals: [string, (typeof groupLooks)[keyof typeof groupLooks], number][] = [
    ['nákupy', groupLooks.Buys, month.bought],
    ['prodeje', groupLooks.Sells, month.sold],
    ['vklady', groupLooks.Deposits, month.deposits],
    ['výběry', groupLooks.Withdrawals, month.withdrawals],
  ];
  return totals
    .filter(([, , amount]) => Math.round(amount) !== 0)
    .map(([label, look, amount]) => ({ label, look, amount: formatMoney(amount) }));
}
