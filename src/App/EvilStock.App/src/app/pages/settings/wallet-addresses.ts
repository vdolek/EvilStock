import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { WalletAddressesService, listAccountsResource, listWalletAddressesResource } from '../../api/generated';
import type { AccountItem, WalletAddressItem } from '../../api/generated/model';
import { Platform, WalletNetwork } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { Dialog } from '../../ui/dialog/dialog';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Select } from '../../ui/select/select';
import { Spinner } from '../../ui/spinner/spinner';
import { NewAccountDialog } from '../import/new-account-dialog';
import { AddressDialog } from './address-dialog';
import { networkTexts, shortAddress } from './wallet-networks';

@Component({
  selector: 'app-wallet-addresses',
  imports: [
    AddressDialog,
    Alert,
    Button,
    Card,
    DataList,
    Dialog,
    EmptyState,
    Icon,
    NewAccountDialog,
    RouterLink,
    Select,
    Spinner,
    Tooltip,
  ],
  templateUrl: './wallet-addresses.html',
  styleUrl: './wallet-addresses.css',
})
export class WalletAddresses {
  private readonly walletAddresses = inject(WalletAddressesService);

  protected readonly networkTexts = networkTexts;
  protected readonly shortAddress = shortAddress;
  protected readonly bitcoinNetwork = WalletNetwork.Bitcoin;
  protected readonly trezor = Platform.Trezor;

  protected readonly accounts = listAccountsResource();
  protected readonly trezorAccounts = computed(() =>
    (this.accounts.hasValue() ? this.accounts.value() : []).filter((account) => account.platform === Platform.Trezor),
  );
  private readonly chosen = signal<string | undefined>(undefined);
  /** The chosen account while it exists, else the first. */
  protected readonly account = computed(() => {
    const accounts = this.trezorAccounts();
    return accounts.find((account) => account.id === this.chosen()) ?? accounts.at(0);
  });
  protected readonly heading = computed(() => {
    const name = this.account()?.name;
    return name ? `Adresy účtu ${name}` : 'Adresy';
  });
  protected readonly noAccount = computed(() => this.accounts.hasValue() && this.trezorAccounts().length === 0);

  protected readonly addresses = listWalletAddressesResource(computed(() => this.account()?.id));

  protected readonly addingAccount = signal(false);
  protected readonly adding = signal(false);
  protected readonly added = signal(false);
  protected readonly accountMissing = signal(false);
  /** The address whose delete waits for a confirmation. */
  protected readonly confirming = signal<WalletAddressItem | undefined>(undefined);
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);

  protected choose(event: Event): void {
    if (event.target instanceof HTMLSelectElement) this.chosen.set(event.target.value);
    this.added.set(false);
    this.accountMissing.set(false);
  }

  protected accountCreated(account: AccountItem): void {
    this.chosen.set(account.id);
    this.accounts.reload();
  }

  protected add(): void {
    this.added.set(false);
    this.accountMissing.set(false);
    this.adding.set(true);
  }

  protected addressAdded(): void {
    this.added.set(true);
    this.addresses.reload();
  }

  protected accountGone(): void {
    this.accountMissing.set(true);
    this.accounts.reload();
  }

  protected accountLabel(account: AccountItem): string {
    return `Trezor · ${account.name}`;
  }

  protected addressCount(count: number): string {
    return `${formatCount(count)} ${plural(count, 'adresa', 'adresy', 'adres')}`;
  }

  protected confirm(address: WalletAddressItem): void {
    this.added.set(false);
    this.deleteFailed.set(false);
    this.confirming.set(address);
  }

  protected closeDelete(open: boolean): void {
    if (!open && !this.deleting()) this.confirming.set(undefined);
  }

  protected async deleteAddress(accountId: string, address: WalletAddressItem): Promise<void> {
    if (this.deleting()) return;
    this.deleting.set(true);
    this.deleteFailed.set(false);
    try {
      await firstValueFrom(this.walletAddresses.deleteWalletAddress(accountId, address.id));
    } catch {
      this.deleteFailed.set(true);
      this.addresses.reload();
      return;
    } finally {
      this.deleting.set(false);
    }
    this.confirming.set(undefined);
    this.addresses.reload();
  }
}
