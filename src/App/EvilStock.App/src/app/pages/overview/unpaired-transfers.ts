import { Component, effect, inject, input, output, signal, untracked } from '@angular/core';
import { TransactionsService } from '../../api/generated';
import type { ExchangeCandidateItem, OpenTransferItem } from '../../api/generated/model';
import { TransactionKind } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { formatCount, formatDay, plural } from '../../ui/format';
import { TransferDecision, describeTransfer } from './transfer-decision';
import { TransferText } from './transfer-text';

/** The warning on transfers without their other side, with what the user may decide about each. */
@Component({
  selector: 'app-unpaired-transfers',
  imports: [Alert, Button, TransferText],
  templateUrl: './unpaired-transfers.html',
  styleUrl: './transfers.css',
})
export class UnpairedTransfers {
  private readonly transactions = inject(TransactionsService);

  readonly transfers = input.required<readonly OpenTransferItem[]>();
  /** After a decision the server took. */
  readonly changed = output();

  protected readonly expanded = signal(false);
  /** The transfer out whose exchange candidates show. */
  protected readonly exchanging = signal<string | undefined>(undefined);
  protected readonly decision = new TransferDecision();

  constructor() {
    effect(() => {
      this.transfers();
      untracked(() => {
        this.decision.busy.set(false);
      });
    });
  }
  protected readonly describeTransfer = describeTransfer;
  protected readonly formatDay = formatDay;
  protected readonly outgoing = TransactionKind.TransferOut;

  protected summary(): string {
    const count = this.transfers().length;
    return `${formatCount(count)} ${plural(count, 'nespárovaný přesun', 'nespárované přesuny', 'nespárovaných přesunů')}.`;
  }

  protected confirm(transfer: OpenTransferItem): void {
    const failure =
      transfer.kind === TransactionKind.TransferOut
        ? 'Výběr se nepodařilo potvrdit. Zkuste to znovu.'
        : 'Vklad se nepodařilo potvrdit. Zkuste to znovu.';
    void this.decision.run(this.transactions.confirmTransaction(transfer.transactionId), failure, () => {
      this.changed.emit();
    });
  }

  protected toggleExchange(transfer: OpenTransferItem): void {
    this.exchanging.update((id) => (id === transfer.transactionId ? undefined : transfer.transactionId));
  }

  protected exchange(transfer: OpenTransferItem, candidate: ExchangeCandidateItem): void {
    const request = this.transactions.exchangeTransaction(transfer.transactionId, {
      transferInId: candidate.transactionId,
    });
    void this.decision.run(request, 'Výměnu se nepodařilo zapsat. Zkuste to znovu.', () => {
      this.exchanging.set(undefined);
      this.changed.emit();
    });
  }
}
