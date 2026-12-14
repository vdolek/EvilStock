import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import {
  AccountsService,
  WalletAddressesService,
  listAccountsResource,
  listWalletAddressesResource,
} from '../../api/generated';
import { Platform, WalletNetwork } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { Field } from '../../ui/field/field';
import { formatCount, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Select } from '../../ui/select/select';
import { networkTexts, shortAddress } from './wallet-networks';

const addressMaxLength = 200;
const nameMaxLength = 100;

interface AddressForm {
  accountId: string;
  network: WalletNetwork;
  address: string;
}

interface AccountForm {
  name: string;
}

type Outcome = 'added' | 'failed';

@Component({
  selector: 'app-wallet-addresses',
  imports: [
    Alert,
    Button,
    Card,
    DataList,
    EmptyState,
    Field,
    FormField,
    FormRoot,
    Icon,
    InputFrame,
    RouterLink,
    Select,
  ],
  templateUrl: './wallet-addresses.html',
  styleUrl: './wallet-addresses.css',
})
export class WalletAddresses {
  private readonly accountsService = inject(AccountsService);
  private readonly walletAddresses = inject(WalletAddressesService);

  protected readonly networks = Object.values(WalletNetwork);
  protected readonly networkTexts = networkTexts;
  protected readonly shortAddress = shortAddress;
  protected readonly bitcoinNetwork = WalletNetwork.Bitcoin;

  protected readonly accounts = listAccountsResource();
  protected readonly trezorAccounts = computed(() =>
    (this.accounts.hasValue() ? this.accounts.value() : []).filter((account) => account.platform === Platform.Trezor),
  );
  protected readonly addingAccount = signal(false);
  /** A new account is asked for when there is none to add an address to. */
  protected readonly showAccountForm = computed(
    () => this.addingAccount() || (this.accounts.hasValue() && this.trezorAccounts().length === 0),
  );

  protected readonly outcome = signal<Outcome | undefined>(undefined);
  /** The address whose delete waits for a confirmation. */
  protected readonly confirming = signal<string | undefined>(undefined);
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);

  protected readonly model = signal<AddressForm>({ accountId: '', network: WalletNetwork.Bitcoin, address: '' });

  protected readonly bitcoin = computed(() => this.model().network === WalletNetwork.Bitcoin);

  protected readonly addresses = listWalletAddressesResource(
    computed(() => (this.model().accountId === '' ? undefined : this.model().accountId)),
  );

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.accountId, { message: 'Vyberte účet.' });
      required(path.address, { message: 'Zadejte adresu.' });
      validate(path.address, ({ value }) =>
        value() !== '' && value().trim() === '' ? { kind: 'blank', message: 'Zadejte adresu.' } : undefined,
      );
      maxLength(path.address, addressMaxLength, { message: 'Adresa je příliš dlouhá.' });
    },
    {
      submission: {
        action: async (field) => {
          this.outcome.set(undefined);
          const { accountId, network, address } = field().value();

          try {
            await firstValueFrom(this.walletAddresses.createWalletAddress(accountId, { network, address }));
          } catch (error) {
            const status = error instanceof HttpErrorResponse ? error.status : 0;
            if (status === 400)
              return {
                fieldTree: field.address,
                kind: 'server',
                message: `${network === WalletNetwork.Bitcoin ? 'Veřejný klíč' : 'Adresa'} neodpovídá síti ${networkTexts[network].name}.`,
              };
            if (status === 409)
              return { fieldTree: field.address, kind: 'server', message: 'Tato adresa už je zadaná.' };
            if (status === 404) {
              this.accounts.reload();
              return { fieldTree: field.accountId, kind: 'server', message: 'Účet už neexistuje.' };
            }

            this.outcome.set('failed');
            return undefined;
          }

          field().reset({ accountId, network, address: '' });
          this.outcome.set('added');
          this.addresses.reload();
          return undefined;
        },
      },
    },
  );

  private readonly accountModel = signal<AccountForm>({ name: '' });

  protected readonly accountForm = form(
    this.accountModel,
    (path) => {
      required(path.name, { message: 'Zadejte název účtu.' });
      validate(path.name, ({ value }) =>
        value() !== '' && value().trim() === ''
          ? { kind: 'blank', message: 'Název nesmí obsahovat jen mezery.' }
          : undefined,
      );
      maxLength(path.name, nameMaxLength, { message: `Název může mít nejvýše ${String(nameMaxLength)} znaků.` });
    },
    {
      submission: {
        action: async (field) => {
          let id: string;
          try {
            ({ id } = await firstValueFrom(
              this.accountsService.createAccount({ platform: Platform.Trezor, name: field().value().name }),
            ));
          } catch (error) {
            const message =
              error instanceof HttpErrorResponse && error.status === 409
                ? 'Účet s tímto názvem už existuje.'
                : 'Účet se nepodařilo založit. Zkuste to znovu.';
            return { fieldTree: field.name, kind: 'server', message };
          }

          this.accounts.reload();
          this.form.accountId().value.set(id);
          field().reset({ name: '' });
          this.addingAccount.set(false);
          return undefined;
        },
      },
    },
  );

  constructor() {
    // The first Trezor account is chosen until the user chooses.
    effect(() => {
      const first = this.trezorAccounts().at(0);
      if (first && this.model().accountId === '') this.form.accountId().value.set(first.id);
    });
  }

  protected addressCount(count: number): string {
    return `${formatCount(count)} ${plural(count, 'adresa', 'adresy', 'adres')}`;
  }

  protected confirm(addressId: string): void {
    this.deleteFailed.set(false);
    this.confirming.set(addressId);
  }

  protected async deleteAddress(addressId: string): Promise<void> {
    if (this.deleting()) return;
    this.deleting.set(true);
    try {
      await firstValueFrom(this.walletAddresses.deleteWalletAddress(this.model().accountId, addressId));
    } catch {
      this.deleteFailed.set(true);
    } finally {
      this.deleting.set(false);
      this.confirming.set(undefined);
    }
    this.addresses.reload();
  }
}
