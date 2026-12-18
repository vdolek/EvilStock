import { Component, computed, effect, inject, linkedSignal, output, signal, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TransactionsService, listUnpairedTransfersResource } from '../../../api/generated';
import type { OpenTransferItem } from '../../../api/generated/model';
import { Platform, TransactionKind } from '../../../api/generated/model';
import { Alert } from '../../../ui/alert/alert';
import { Badge } from '../../../ui/badge/badge';
import { Button } from '../../../ui/button/button';
import { Card } from '../../../ui/card/card';
import { DataList } from '../../../ui/data-list/data-list';
import { Dialog } from '../../../ui/dialog/dialog';
import { EmptyState } from '../../../ui/empty-state/empty-state';
import { formatCount, formatDay, plural } from '../../../ui/format';
import { keptPage } from '../../../ui/pager/kept-page';
import { PagedList } from '../../../ui/pager/paged-list';
import { Private } from '../../../ui/private/private';
import { Spinner } from '../../../ui/spinner/spinner';
import { TransferDecision, direction, formatAmount, formatValue, nameOf, placeOf } from './transfer-words';
import { ShownNames } from '../../../investments/names';

/**
 * The transfers without their other side, by pages: a transfer in is confirmed as a deposit, a transfer out as
 * a withdrawal or, for a coin, paired in a dialog as an exchange for an arrival of another coin.
 */
@Component({
  selector: 'app-unpaired-transfers',
  imports: [Alert, Badge, Button, Card, DataList, Dialog, EmptyState, PagedList, Private, RouterLink, Spinner],
  templateUrl: './unpaired-transfers.html',
  styleUrl: './transfer-lists.css',
})
export class UnpairedTransfers {
  private readonly transactions = inject(TransactionsService);

  /** After a decision the server took. */
  readonly changed = output();

  protected readonly pageSize = signal(20);
  protected readonly page = linkedSignal({ source: this.pageSize, computation: () => 1 });
  private readonly resource = listUnpairedTransfersResource(
    computed(() => ({ page: this.page(), pageSize: this.pageSize() })),
  );
  protected readonly result = keptPage(this.resource);
  readonly total = computed(() => this.result()?.total);
  protected readonly loading = this.resource.isLoading;
  protected readonly loadFailed = computed(() => this.resource.error() !== undefined);

  protected readonly decision = new TransferDecision();
  /** The transfer out the exchange dialog is for. */
  protected readonly exchanging = signal<OpenTransferItem | undefined>(undefined);
  protected readonly dialogOpen = linkedSignal(() => this.exchanging() !== undefined);
  protected readonly chosen = linkedSignal<OpenTransferItem | undefined, string | undefined>({
    source: this.exchanging,
    computation: (transfer) => transfer?.exchangeCandidates.at(0)?.transactionId,
  });

  protected readonly outgoing = TransactionKind.TransferOut;
  protected readonly portu = Platform.Portu;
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
      if (this.dialogOpen()) return;
      untracked(() => {
        this.exchanging.set(undefined);
      });
    });
    // A page emptied by decisions moves to the last page that has rows.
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

  protected confirm(transfer: OpenTransferItem): void {
    const failure =
      transfer.kind === TransactionKind.TransferOut
        ? 'Výběr se nepodařilo potvrdit. Zkuste to znovu.'
        : 'Vklad se nepodařilo potvrdit. Zkuste to znovu.';
    const request = this.transactions.confirmTransaction(transfer.transactionId);
    void this.decision.run(transfer.transactionId, request, failure, () => {
      this.changed.emit();
    });
  }

  protected exchange(): void {
    const transfer = this.exchanging();
    const transferInId = this.chosen();
    if (!transfer || !transferInId) return;
    const request = this.transactions.exchangeTransaction(transfer.transactionId, { transferInId });
    void this.decision.run('exchange', request, 'Výměnu se nepodařilo zapsat. Zkuste to znovu.', () => {
      this.exchanging.set(undefined);
      this.changed.emit();
    });
  }
}
