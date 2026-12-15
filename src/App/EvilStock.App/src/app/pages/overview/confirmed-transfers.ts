import { Component, effect, inject, input, output, signal, untracked } from '@angular/core';
import { TransactionsService } from '../../api/generated';
import type { ConfirmedTransferItem } from '../../api/generated/model';
import { TransactionKind } from '../../api/generated/model';
import { Button } from '../../ui/button/button';
import { formatCount, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { TransferDecision, describeTransfer } from './transfer-decision';
import { TransferText } from './transfer-text';

/** The transfers the user confirmed or paired as an exchange, each of which can be taken back. */
@Component({
  selector: 'app-confirmed-transfers',
  imports: [Button, Icon, TransferText],
  templateUrl: './confirmed-transfers.html',
  styleUrl: './transfers.css',
  host: { role: 'region', 'aria-label': 'Potvrzené přesuny' },
})
export class ConfirmedTransfers {
  private readonly transactions = inject(TransactionsService);

  readonly transfers = input.required<readonly ConfirmedTransferItem[]>();
  /** After a confirmation was taken back. */
  readonly changed = output();

  protected readonly expanded = signal(false);
  protected readonly decision = new TransferDecision();

  constructor() {
    effect(() => {
      this.transfers();
      untracked(() => {
        this.decision.busy.set(false);
      });
    });
  }

  protected summary(): string {
    const count = this.transfers().length;
    return `${formatCount(count)} ${plural(count, 'potvrzený přesun', 'potvrzené přesuny', 'potvrzených přesunů')}.`;
  }

  protected ending(transfer: ConfirmedTransferItem): string {
    if (transfer.exchangedFor) return `· výměna za ${transfer.exchangedFor}`;
    return `· ${transfer.kind === TransactionKind.TransferOut ? 'výběr' : 'vklad'}`;
  }

  protected readonly describeTransfer = describeTransfer;

  protected takeBack(transfer: ConfirmedTransferItem): void {
    const request = this.transactions.deleteTransactionConfirmation(transfer.transactionId);
    void this.decision.run(request, 'Potvrzení se nepodařilo vrátit. Zkuste to znovu.', () => {
      this.changed.emit();
    });
  }
}
