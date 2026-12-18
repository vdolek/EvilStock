import { computed, signal } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import type { Platform } from '../../../api/generated/model';
import { TransactionKind } from '../../../api/generated/model';
import type { BadgeTone } from '../../../ui/badge/badge';
import type { IconName } from '../../../ui/icon/icons';
import { formatExactQuantity, formatMoney } from '../../../ui/format';
import type { PortfolioNames } from '../../../investments/names';

/**
 * One request on a transfer at a time, named by the action that sent it; after success it stays running until the
 * transfers reload.
 */
export class TransferDecision {
  /** The action whose request runs. */
  readonly running = signal<string | undefined>(undefined);
  readonly busy = computed(() => this.running() !== undefined);
  readonly failed = signal<string | undefined>(undefined);

  async run(action: string, request: Observable<unknown>, failure: string, done: () => void): Promise<void> {
    this.running.set(action);
    this.failed.set(undefined);
    try {
      await firstValueFrom(request, { defaultValue: undefined });
    } catch {
      this.failed.set(failure);
      this.running.set(undefined);
      return;
    }
    done();
  }

  /** Ends the run once the transfers reloaded. */
  finish(): void {
    this.running.set(undefined);
  }
}

export interface Direction {
  text: string;
  tone: BadgeTone;
  icon: IconName;
}

export function direction(kind: TransactionKind): Direction {
  return kind === TransactionKind.TransferOut
    ? { text: 'Odchod', tone: 'info', icon: 'arrow-up-right' }
    : { text: 'Příchod', tone: 'success', icon: 'arrow-down-right' };
}

interface Side {
  platform: Platform;
  account: string;
  portfolio: string;
}

/** The portfolio's name as shown. */
export function nameOf(side: Side, names: PortfolioNames): string {
  return names.portfolio(side.platform, side.account, side.portfolio).name;
}

/** Where the portfolio lives, under its name. */
export function placeOf(side: Side, names: PortfolioNames): string {
  return names.portfolio(side.platform, side.account, side.portfolio).where;
}

/** A quantity moved: koruny as money, a coin or a share with its symbol. */
export function formatAmount(quantity: number, symbol: string): string {
  return symbol === 'CZK' ? formatMoney(quantity) : `${formatExactQuantity(quantity)} ${symbol}`;
}

/** The value of the day, a dash without one. */
export function formatValue(value: number | null | undefined): string {
  return value == null ? '–' : formatMoney(value);
}
