import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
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
import { Spinner } from '../../ui/spinner/spinner';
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
    Spinner,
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
  /** Without an account to add an address to, a new one is asked for. */
  protected readonly noAccount = computed(() => this.accounts.hasValue() && this.trezorAccounts().length === 0);
  protected readonly showAccountForm = computed(() => this.addingAccount() || this.noAccount());

  protected readonly outcome = signal<Outcome | undefined>(undefined);
  /** The address whose delete waits for a confirmation. */
  protected readonly confirming = signal<string | undefined>(undefined);
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);

  protected readonly model = signal<AddressForm>({ accountId: '', network: WalletNetwork.Bitcoin, address: '' });

  private readonly chosenAccount = computed(() => this.model().accountId);

  protected readonly bitcoin = computed(() => this.model().network === WalletNetwork.Bitcoin);

  protected readonly addresses = listWalletAddressesResource(
    computed(() => (this.chosenAccount() === '' ? undefined : this.chosenAccount())),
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
            if (status === 400 && names(error, 'accountId'))
              return { fieldTree: field.accountId, kind: 'server', message: 'Účet není účet Trezor.' };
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

          this.created.set(id);
          this.accounts.reload();
          field().reset({ name: '' });
          this.addingAccount.set(false);
          return undefined;
        },
      },
    },
  );

  /** An account the user created, chosen once the list holds it. */
  private readonly created = signal<string | undefined>(undefined);

  constructor() {
    // A created account, else the chosen one while it exists, else the first.
    effect(() => {
      if (!this.accounts.hasValue()) return;
      const ids = this.trezorAccounts().map((account) => account.id);
      const created = this.created();
      const chosen = this.model().accountId;
      const next = created && ids.includes(created) ? created : ids.includes(chosen) ? chosen : (ids[0] ?? '');
      if (created && ids.includes(created)) this.created.set(undefined);
      if (next !== chosen) this.form.accountId().value.set(next);
    });

    // Another account starts without the messages of the last one.
    effect(() => {
      this.chosenAccount();
      untracked(() => {
        this.outcome.set(undefined);
        this.deleteFailed.set(false);
        this.confirming.set(undefined);
      });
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

/** Whether a validation problem names the field, whatever the case of its key. */
function names(error: unknown, field: string): boolean {
  const errors: unknown =
    error instanceof HttpErrorResponse ? (error.error as { errors?: unknown } | null)?.errors : undefined;
  return (
    typeof errors === 'object' &&
    errors !== null &&
    Object.keys(errors).some((key) => key.toLowerCase() === field.toLowerCase())
  );
}
