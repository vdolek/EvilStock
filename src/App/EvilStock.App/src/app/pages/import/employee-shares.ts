import { Component, computed, inject, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ShareEntriesService, listAccountsResource, listShareEntriesResource } from '../../api/generated';
import type { AccountItem, ShareEntryItem } from '../../api/generated/model';
import { Platform, ShareEntryKind } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { Dialog } from '../../ui/dialog/dialog';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatDay, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { Select } from '../../ui/select/select';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { NewAccountDialog } from './new-account-dialog';
import { detailOf, ShareEntryDialog } from './share-entry-dialog';

const dollars = new Intl.NumberFormat('cs-CZ', { minimumFractionDigits: 2, maximumFractionDigits: 6 });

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
    NewAccountDialog,
    Private,
    Select,
    ShareEntryDialog,
    StatTile,
  ],
  templateUrl: './employee-shares.html',
  styleUrl: './employee-shares.css',
})
export class EmployeeShares {
  private readonly shares = inject(ShareEntriesService);

  /** After every entry or delete the server saved. */
  readonly changed = output();

  protected readonly ibi = Platform.EmployeeShares;
  protected readonly accounts = listAccountsResource();
  protected readonly ibiAccounts = computed(() =>
    (this.accounts.hasValue() ? this.accounts.value() : []).filter(
      (account) => account.platform === Platform.EmployeeShares,
    ),
  );
  private readonly chosen = signal<string | undefined>(undefined);
  /** The chosen account while it exists, else the first. */
  protected readonly account = computed(() => {
    const accounts = this.ibiAccounts();
    return accounts.find((account) => account.id === this.chosen()) ?? accounts.at(0);
  });
  protected readonly addingAccount = signal(false);
  protected readonly entering = signal(false);

  /** The entry whose delete waits for a confirmation. */
  protected readonly confirming = signal<ShareEntryItem | undefined>(undefined);
  protected readonly deleting = signal(false);
  /** Why the server refused the last delete. */
  protected readonly deleteRefused = signal<string | undefined>(undefined);

  protected readonly entries = listShareEntriesResource(computed(() => this.account()?.id));

  protected choose(event: Event): void {
    if (event.target instanceof HTMLSelectElement) this.chosen.set(event.target.value);
  }

  protected accountCreated(account: AccountItem): void {
    this.chosen.set(account.id);
    this.accounts.reload();
  }

  protected entered(saved: boolean): void {
    this.entries.reload();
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
    this.changed.emit();
  }

  protected accountLabel(account: AccountItem): string {
    return `IBI · ${account.name}`;
  }

  protected entryCount(count: number): string {
    return `${formatCount(count)} ${plural(count, 'zápis', 'zápisy', 'zápisů')}`;
  }

  protected kindName(entry: ShareEntryItem): string {
    return entry.kind === ShareEntryKind.Vesting ? 'přidělení' : 'prodeje';
  }

  protected quantity(entry: ShareEntryItem): string {
    return `${entry.kind === ShareEntryKind.Vesting ? '+' : '−'}${formatCount(entry.quantity)}`;
  }

  protected dollars(amount: number | null | undefined): string {
    return amount === null || amount === undefined ? '' : `${dollars.format(amount)} USD`;
  }

  protected readonly formatCount = formatCount;
  protected readonly formatDay = formatDay;
  protected readonly vesting = ShareEntryKind.Vesting;
}
