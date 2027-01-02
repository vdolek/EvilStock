import { freshRead } from '../../cache/api-cache';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { AccountsService, listAccountsResource, previewAccountDeleteResource } from '../../api/generated';
import type { AccountItem, Platform } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Card } from '../../ui/card/card';
import { Dialog } from '../../ui/dialog/dialog';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import type { IconName } from '../../ui/icon/icons';
import { Spinner } from '../../ui/spinner/spinner';
import { platformNames } from '../../investments/names';
import { RenameAccountDialog } from './rename-account-dialog';

interface Removed {
  icon: IconName;
  text: string;
  warning?: boolean;
}

/** The accounts of a platform, each renamed or deleted with everything it holds. */
@Component({
  selector: 'app-account-list',
  imports: [Alert, Button, Card, Dialog, EmptyState, Icon, RenameAccountDialog, Spinner, Tooltip],
  templateUrl: './account-list.html',
  styleUrl: './account-list.css',
})
export class AccountList {
  private readonly accountsService = inject(AccountsService);

  readonly platform = input.required<Platform>();
  /** A Trading 212 account keeps the name its download finds it by. */
  readonly renamable = input(true);
  /** After an account was renamed or deleted. */
  readonly changed = output();

  protected readonly accounts = listAccountsResource();
  protected readonly platformAccounts = computed(() =>
    (this.accounts.hasValue() ? this.accounts.value() : []).filter((account) => account.platform === this.platform()),
  );
  protected readonly platformName = computed(() => platformNames[this.platform()]);
  protected readonly formatCount = formatCount;

  protected readonly renaming = signal<AccountItem | undefined>(undefined);
  protected readonly confirming = signal<AccountItem | undefined>(undefined);
  protected readonly deleting = signal(false);
  /** Why the last delete failed. */
  protected readonly deleteError = signal<string | undefined>(undefined);
  private readonly preview = previewAccountDeleteResource(
    computed(() => this.confirming()?.id),
    { context: freshRead() },
  );
  protected readonly previewFailed = computed(() => this.preview.error() !== undefined);

  /** What the delete takes, once counted. */
  protected readonly removed = computed<Removed[] | undefined>(() => {
    if (!this.preview.hasValue()) return undefined;
    const counts = this.preview.value();
    const removed: Removed[] = [
      {
        icon: 'folder',
        text: `${formatCount(counts.portfolios)} ${plural(counts.portfolios, 'portfolio', 'portfolia', 'portfolií')}`,
      },
      {
        icon: 'list',
        text: `${formatCount(counts.transactions)} ${plural(counts.transactions, 'transakce', 'transakce', 'transakcí')}`,
      },
      {
        icon: 'history',
        text: `${formatCount(counts.importRuns)} ${plural(counts.importRuns, 'běh', 'běhy', 'běhů')} v historii importů`,
      },
    ];
    if (counts.walletAddresses > 0)
      removed.push({
        icon: 'wallet',
        text: `${formatCount(counts.walletAddresses)} ${plural(counts.walletAddresses, 'adresa', 'adresy', 'adres')} peněženky`,
      });
    if (counts.unpairedTransfers > 0)
      removed.push({
        icon: 'arrows-exchange',
        text: `${formatCount(counts.unpairedTransfers)} ${plural(counts.unpairedTransfers, 'přesun z jiného účtu se rozpojí', 'přesuny z jiných účtů se rozpojí', 'přesunů z jiných účtů se rozpojí')}`,
        warning: true,
      });
    if (counts.purchases > 0)
      removed.push({
        icon: 'coins',
        text: `${formatCount(counts.purchases)} ${plural(counts.purchases, 'nákup', 'nákupy', 'nákupů')} z AnyCoinu bez příchodu`,
        warning: true,
      });
    return removed;
  });

  reload(): void {
    this.accounts.reload();
  }

  protected portfolios(account: AccountItem): string {
    const count = account.portfolios.length;
    return `${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`;
  }

  protected renamed(): void {
    this.accounts.reload();
    this.changed.emit();
  }

  protected confirm(account: AccountItem): void {
    this.deleteError.set(undefined);
    this.confirming.set(account);
  }

  protected closeDialog(open: boolean): void {
    if (!open && !this.deleting()) this.confirming.set(undefined);
  }

  protected async deleteAccount(account: AccountItem): Promise<void> {
    this.deleting.set(true);
    this.deleteError.set(undefined);
    try {
      await firstValueFrom(this.accountsService.deleteAccount(account.id));
    } catch (error) {
      this.deleteError.set(
        error instanceof HttpErrorResponse && error.status === 409
          ? 'Právě probíhá stahování. Smažte účet po jeho dokončení.'
          : 'Účet se nepodařilo smazat.',
      );
      return;
    } finally {
      this.deleting.set(false);
    }
    if (this.confirming() === account) this.confirming.set(undefined);
    this.accounts.reload();
    this.changed.emit();
  }
}
