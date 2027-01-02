import { Component, computed, inject, output, signal, viewChild } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ShareEntriesService, listAccountsResource, listShareEntriesResource } from '../../api/generated';
import type { AccountItem, ShareEntriesItem, ShareEntryItem } from '../../api/generated/model';
import { Platform, ShareEntryKind } from '../../api/generated/model';
import { PortfolioNames } from '../../investments/names';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { Dialog } from '../../ui/dialog/dialog';
import { EmptyState } from '../../ui/empty-state/empty-state';
import {
  formatCount,
  formatCurrency,
  formatCurrencyUnitPrice,
  formatDay,
  formatMoney,
  formatExactQuantity,
  plural,
  formatRate,
} from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { PrivateMode } from '../../ui/private/private-mode';
import { Select } from '../../ui/select/select';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { ShareAccountDialog } from './share-account-dialog';
import { detailOf, ShareEntryDialog } from './share-entry-dialog';
import { ShareTaxCard } from './share-tax-card';
import { StockStrip } from './stock-strip';

@Component({
  selector: 'app-employee-shares',
  imports: [
    Alert,
    Badge,
    Button,
    Card,
    DataList,
    Dialog,
    EmptyState,
    Icon,
    Private,
    Select,
    ShareAccountDialog,
    ShareEntryDialog,
    ShareTaxCard,
    StatTile,
    StockStrip,
    Tooltip,
  ],
  templateUrl: './employee-shares.html',
  styleUrl: './employee-shares.css',
})
export class EmployeeShares {
  private readonly shares = inject(ShareEntriesService);
  protected readonly privateMode = inject(PrivateMode);

  /** After every entry or delete the server saved. */
  readonly changed = output();

  protected readonly accounts = listAccountsResource();
  protected readonly shareAccounts = computed(() =>
    (this.accounts.hasValue() ? this.accounts.value() : []).filter(
      (account) => account.platform === Platform.EmployeeShares,
    ),
  );
  protected readonly names = computed(() => new PortfolioNames(this.accounts.hasValue() ? this.accounts.value() : []));
  private readonly chosen = signal<string | undefined>(undefined);
  /** The chosen account while it exists, else the first. */
  protected readonly account = computed(() => {
    const accounts = this.shareAccounts();
    return accounts.find((account) => account.id === this.chosen()) ?? accounts.at(0);
  });
  protected readonly heading = computed(() => {
    const name = this.account()?.name;
    return name ? `Zápisy účtu ${name}` : 'Zápisy';
  });
  protected readonly addingAccount = signal(false);
  protected readonly entering = signal(false);

  /** The entry whose delete waits for a confirmation. */
  protected readonly confirming = signal<ShareEntryItem | undefined>(undefined);
  protected readonly deleting = signal(false);
  /** Why the server refused the last delete. */
  protected readonly deleteRefused = signal<string | undefined>(undefined);

  protected readonly entries = listShareEntriesResource(computed(() => this.account()?.id));
  private readonly taxes = viewChild(ShareTaxCard);

  protected choose(event: Event): void {
    if (event.target instanceof HTMLSelectElement) this.chosen.set(event.target.value);
  }

  /** Reads the accounts again after another card changed them. */
  reloadAccounts(): void {
    this.accounts.reload();
  }

  protected accountCreated(account: AccountItem): void {
    this.chosen.set(account.id);
    this.accounts.reload();
  }

  protected entered(saved: boolean): void {
    this.entries.reload();
    this.taxes()?.reload();
    if (saved) this.changed.emit();
  }

  protected confirm(entry: ShareEntryItem): void {
    this.deleteRefused.set(undefined);
    this.confirming.set(entry);
  }

  protected closeDelete(open: boolean): void {
    if (!open && !this.deleting()) this.confirming.set(undefined);
  }

  protected async deleteEntry(accountId: string, entry: ShareEntryItem): Promise<void> {
    if (this.deleting()) return;
    this.deleting.set(true);
    this.deleteRefused.set(undefined);
    try {
      await firstValueFrom(this.shares.deleteShareEntry(accountId, entry.id));
    } catch (error) {
      this.deleteRefused.set(detailOf(error) ?? 'Zápis se nepodařilo smazat. Zkuste to znovu.');
      this.entries.reload();
      return;
    } finally {
      this.deleting.set(false);
    }
    this.confirming.set(undefined);
    this.entries.reload();
    this.taxes()?.reload();
    this.changed.emit();
  }

  /** The sale dialog's subtitle: `Acme · ACME · USD`. */
  protected entryTitle(account: AccountItem): string {
    return account.share === undefined || account.share === null
      ? account.name
      : `${account.name} · ${account.share.symbol} · ${account.share.currency}`;
  }

  /** `Cena 8,17 USD · kurz ČNB 21,03`, or nothing before the first price download. */
  protected valueDetail(shares: ShareEntriesItem, currency: string): string {
    if (shares.price === null || shares.price === undefined) return 'Cena zatím nestažena';
    const price = `Cena ${formatCurrencyUnitPrice(shares.price, currency)}`;
    return currency === 'CZK' || shares.rate === null || shares.rate === undefined
      ? price
      : `${price} · kurz ČNB ${formatRate(shares.rate)}`;
  }

  protected value(shares: ShareEntriesItem): string {
    return shares.value === null || shares.value === undefined ? '—' : formatMoney(shares.value);
  }

  protected entryCount(count: number): string {
    return `${formatCount(count)} ${plural(count, 'zápis', 'zápisy', 'zápisů')}`;
  }

  protected kindName(entry: ShareEntryItem): string {
    return entry.kind === ShareEntryKind.Vesting ? 'přidělení' : 'prodeje';
  }

  protected quantity(entry: ShareEntryItem): string {
    return `${entry.kind === ShareEntryKind.Vesting ? '+' : '−'}${formatExactQuantity(entry.quantity)}`;
  }

  protected unitPrice(price: number | null | undefined, currency: string | undefined): string {
    return price === null || price === undefined ? '' : formatCurrencyUnitPrice(price, currency ?? '').trimEnd();
  }

  protected amount(amount: number | null | undefined, currency: string | undefined): string {
    return amount === null || amount === undefined ? '' : formatCurrency(amount, currency ?? '').trimEnd();
  }

  protected readonly formatCount = formatCount;
  protected readonly formatExactQuantity = formatExactQuantity;
  protected readonly formatDay = formatDay;
  protected readonly vesting = ShareEntryKind.Vesting;
}
