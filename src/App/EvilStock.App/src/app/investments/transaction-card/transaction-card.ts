import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Params } from '@angular/router';
import type { GetTransactionsParams, JournalGroup } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Chips } from '../../ui/chips/chips';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount } from '../../ui/format';
import { Spinner } from '../../ui/spinner/spinner';
import { groupChips } from '../journal';
import { TransactionList } from '../transaction-list/transaction-list';
import { transactionPages } from '../transaction-pages';

/** The transactions of a detail in a card, with the kind chips, the next 50 on request and a link to all of them. */
@Component({
  selector: 'app-transaction-card',
  imports: [Alert, BusyOverlay, Button, Card, Chips, EmptyState, RouterLink, Spinner, TransactionList],
  template: `
    <app-card [heading]="heading()" icon="receipt" [subtitle]="subtitle()" [flush]="true">
      <a
        cardActions
        appButton
        variant="ghost"
        icon="arrow-right"
        [small]="true"
        routerLink="/transactions"
        [queryParams]="allParams()"
      >
        Všechny v Transakcích
      </a>
      @if (pages.list.error()) {
        <app-alert class="error" tone="error">
          Transakce se nepodařilo načíst.
          <button appButton type="button" icon="refresh" variant="ghost" [small]="true" (click)="pages.list.reload()">
            Zkusit znovu
          </button>
        </app-alert>
      } @else if (pages.data(); as data) {
        <app-chips
          class="groups"
          label="Druh transakce"
          [options]="chips()"
          [allCount]="allCount()"
          [(value)]="groups"
        />
        <app-busy-overlay [busy]="pages.reloading()" text="Načítám transakce…" [flush]="true">
          @if (pages.items().length > 0) {
            <app-transaction-list
              [label]="heading()"
              [items]="pages.items()"
              [months]="data.months"
              [showAsset]="showAsset()"
              [showPortfolio]="showPortfolio()"
            />
          } @else {
            <app-empty-state icon="receipt" text="V období tu není žádná transakce." />
          }
        </app-busy-overlay>
        @if (pages.items().length < data.total) {
          <div class="more">
            <span class="shown">{{ shown(data.total) }}</span>
            <button
              appButton
              type="button"
              icon="chevrons-down"
              [small]="true"
              [busy]="pages.loadingMore()"
              (click)="pages.loadMore()"
            >
              Načíst další
            </button>
          </div>
        }
      } @else {
        <app-spinner text="Načítám transakce…" [block]="true" />
      }
    </app-card>
  `,
  styleUrl: './transaction-card.css',
})
export class TransactionCard {
  /** What the transactions are of, without a page; none while it is not known. */
  readonly query = input.required<GetTransactionsParams | undefined>();
  readonly heading = input('Transakce');
  readonly subtitle = input<string>();
  /** The query of the Transakce page that shows the same transactions. */
  readonly allParams = input.required<Params>();
  readonly showAsset = input(true);
  readonly showPortfolio = input(true);

  protected readonly groups = signal<ReadonlySet<JournalGroup>>(new Set());
  protected readonly pages = transactionPages(
    computed(() => {
      const query = this.query();
      const groups = this.groups();
      return query && (groups.size > 0 ? { ...query, groups: [...groups] } : query);
    }),
  );
  protected readonly chips = computed(() => groupChips(this.pages.data()?.groups ?? []));
  protected readonly allCount = computed(() => this.pages.data()?.groups.reduce((sum, group) => sum + group.count, 0));

  protected shown(total: number): string {
    return `Zobrazeno ${formatCount(this.pages.items().length)} z ${formatCount(total)}`;
  }
}
