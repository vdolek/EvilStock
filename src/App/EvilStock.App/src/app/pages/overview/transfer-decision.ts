import { signal } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { TransactionKind } from '../../api/generated/model';
import { formatDay, formatMoney, formatQuantity } from '../../ui/format';

/** One request on a transfer at a time; after success it stays busy until the transfers reload. */
export class TransferDecision {
  readonly busy = signal(false);
  readonly failed = signal<string | undefined>(undefined);

  async run(request: Observable<unknown>, failure: string, done: () => void): Promise<void> {
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      await firstValueFrom(request, { defaultValue: undefined });
    } catch {
      this.failed.set(failure);
      this.busy.set(false);
      return;
    }
    done();
  }
}

/** A transfer in words; the quantity and the value blur in the private mode. */
export interface TransferWords {
  lead: string;
  quantity: string;
  value?: string;
}

export type DescribedTransfer = Parameters<typeof describeTransfer>[0];

export function describeTransfer(transfer: {
  day: string;
  portfolio: string;
  kind: TransactionKind;
  symbol: string;
  quantity: number;
  value?: number | null;
}): TransferWords {
  const direction = transfer.kind === TransactionKind.TransferOut ? 'odchod' : 'příchod';
  return {
    lead: `${formatDay(transfer.day)} · ${transfer.portfolio} · ${direction}`,
    quantity: `${formatQuantity(transfer.quantity)} ${transfer.symbol}`,
    value: transfer.value == null || transfer.symbol === 'CZK' ? undefined : formatMoney(transfer.value),
  };
}
