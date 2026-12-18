import { Component, computed, effect, inject, linkedSignal, output, signal, untracked } from '@angular/core';
import { TransactionsService, listConfirmedTransfersResource } from '../../../api/generated';
import type { ConfirmedTransferItem } from '../../../api/generated/model';
import { TransactionKind } from '../../../api/generated/model';
import { Alert } from '../../../ui/alert/alert';
import { Badge } from '../../../ui/badge/badge';
import { Button } from '../../../ui/button/button';
import { Card } from '../../../ui/card/card';
import { DataList } from '../../../ui/data-list/data-list';
import { EmptyState } from '../../../ui/empty-state/empty-state';
import { formatCount, formatDay, plural } from '../../../ui/format';
import type { IconName } from '../../../ui/icon/icons';
import { keptPage } from '../../../ui/pager/kept-page';
import { PagedList } from '../../../ui/pager/paged-list';
import { Private } from '../../../ui/private/private';
import { Spinner } from '../../../ui/spinner/spinner';
import { TransferDecision, direction, formatAmount, formatValue, nameOf, placeOf } from './transfer-words';
import { ShownNames } from '../../../investments/names';

/** The transfers the user decided about, by pages; a decision can be taken back. */
@Component({
  selector: 'app-confirmed-transfers',
  imports: [Alert, Badge, Button, Card, DataList, EmptyState, PagedList, Private, Spinner],
  templateUrl: './confirmed-transfers.html',
  styleUrl: './transfer-lists.css',
})
export class ConfirmedTransfers {
  private readonly transactions = inject(TransactionsService);

  /** After a decision was taken back. */
  readonly changed = output();

  protected readonly pageSize = signal(20);
  protected readonly page = linkedSignal({ source: this.pageSize, computation: () => 1 });
  private readonly resource = listConfirmedTransfersResource(
    computed(() => ({ page: this.page(), pageSize: this.pageSize() })),
  );
  protected readonly result = keptPage(this.resource);
  readonly total = computed(() => this.result()?.total);
  protected readonly loading = this.resource.isLoading;
  protected readonly loadFailed = computed(() => this.resource.error() !== undefined);
  protected readonly decision = new TransferDecision();

  protected readonly direction = direction;
  private readonly names = inject(ShownNames);

  protected placeOf(side: Parameters<typeof placeOf>[0]): string {
    return placeOf(side, this.names.value());
  }

  protected nameOf(side: Parameters<typeof nameOf>[0]): string {
    return nameOf(side, this.names.value());
  }
  protected readonly formatDay = formatDay;
  protected readonly formatAmount = formatAmount;
  protected readonly formatValue = formatValue;

  constructor() {
    effect(() => {
      this.result();
      untracked(() => {
        this.decision.finish();
      });
    });
    effect(() => {
      const result = this.result();
      if (result?.items.length === 0 && result.total > 0) this.page.set(Math.ceil(result.total / this.pageSize()));
    });
  }

  reload(): void {
    this.resource.reload();
  }

  protected countText(total: number): string {
    return `${formatCount(total)} ${plural(total, 'přesun', 'přesuny', 'přesunů')}`;
  }

  protected decided(transfer: ConfirmedTransferItem): { text: string; icon: IconName } {
    if (transfer.exchangedFor) return { text: `Výměna za ${transfer.exchangedFor}`, icon: 'arrows-exchange' };
    return transfer.kind === TransactionKind.TransferOut
      ? { text: 'Výběr', icon: 'transfer-out' }
      : { text: 'Vklad', icon: 'transfer-in' };
  }

  protected takeBack(transfer: ConfirmedTransferItem): void {
    const request = this.transactions.deleteTransactionConfirmation(transfer.transactionId);
    void this.decision.run(transfer.transactionId, request, 'Rozhodnutí se nepodařilo vrátit. Zkuste to znovu.', () => {
      this.changed.emit();
    });
  }
}
