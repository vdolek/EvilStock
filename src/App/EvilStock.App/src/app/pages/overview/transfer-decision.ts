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

export function describeTransfer(transfer: {
  day: string;
  portfolio: string;
  kind: TransactionKind;
  symbol: string;
  quantity: number;
  value?: number | null;
}): string {
  const direction = transfer.kind === TransactionKind.TransferOut ? 'odchod' : 'příchod';
  const value = transfer.value == null || transfer.symbol === 'CZK' ? '' : ` · ${formatMoney(transfer.value)}`;
  return `${formatDay(transfer.day)} · ${transfer.portfolio} · ${direction} ${formatQuantity(transfer.quantity)} ${transfer.symbol}${value}`;
}
