import { signal } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { TransactionKind } from '../../api/generated/model';
import { formatDay } from '../../ui/format';

/** One request on a transfer at a time; a failure leaves its sentence. */
export class TransferDecision {
  readonly busy = signal(false);
  readonly failed = signal<string | undefined>(undefined);

  async run(request: Observable<unknown>, failure: string, done: () => void): Promise<void> {
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      await firstValueFrom(request, { defaultValue: undefined });
      done();
    } catch {
      this.failed.set(failure);
    } finally {
      this.busy.set(false);
    }
  }
}

export function describeTransfer(transfer: {
  day: string;
  portfolio: string;
  kind: TransactionKind;
  symbol: string;
}): string {
  const direction = transfer.kind === TransactionKind.TransferOut ? 'odchod' : 'příchod';
  return `${formatDay(transfer.day)} · ${transfer.portfolio} · ${direction} ${transfer.symbol}`;
}
