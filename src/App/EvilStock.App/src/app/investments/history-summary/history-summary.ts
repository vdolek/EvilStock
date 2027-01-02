import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { InvestmentHistoryItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { pragueDay } from '../../ui/calendar/day';
import {
  formatAnnualPercent,
  formatCount,
  formatDateTime,
  formatDay,
  formatMoney,
  formatPercent,
  formatQuantity,
  formatSignedMoney,
  formatTime,
  plural,
} from '../../ui/format';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { isStaleDay } from '../holdings-table/holdings-table';
import { periodNames } from '../period';
import { Selection } from '../selection';
import { sourceLinks } from '../selection-tree';
import { ValueCard } from '../value-card/value-card';

interface StaleAccount {
  text: string;
  link: string;
}

/** The warnings, the chart and the tiles of a history in the page's selection and period. */
@Component({
  selector: 'app-history-summary',
  imports: [Alert, Button, RouterLink, StatTile, ValueCard],
  templateUrl: './history-summary.html',
  styleUrl: './history-summary.css',
})
export class HistorySummary {
  readonly history = input.required<InvestmentHistoryItem>();

  protected readonly selection = inject(Selection);
  protected readonly period = this.selection.period;
  protected readonly periodName = computed(() => periodNames[this.period()]);
  protected readonly lastDay = computed(() => this.history().days.at(-1));
  protected readonly expanded = signal(false);
  protected readonly staleShown = signal(true);

  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatDay = formatDay;
  protected readonly formatQuantity = formatQuantity;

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
          text: `${this.selection.names().account(portfolio.platform, portfolio.account)} má data jen k ${formatDay(portfolio.dataAsOf)}.`,
          link: sourceLinks[portfolio.platform],
        });
    }
    return [...accounts.values()];
  }

  protected assetsWithoutPrice(history: InvestmentHistoryItem): string {
    const count = new Set(history.assetsWithoutPrice.map((asset) => asset.symbol)).size;
    return `${formatCount(count)} ${plural(count, 'aktivum nemá', 'aktiva nemají', 'aktiv nemá')} cenu.`;
  }

  protected stalePrices(history: InvestmentHistoryItem): string {
    const count = history.stalePrices.length;
    return `${formatCount(count)} ${plural(count, 'aktivum nemá', 'aktiva nemají', 'aktiv nemá')} 7 dní novou cenu.`;
  }

  protected unpairedTransfers(count: number): string {
    return `${formatCount(count)} ${plural(count, 'nespárovaný přesun', 'nespárované přesuny', 'nespárovaných přesunů')} ve výběru.`;
  }
}
