import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { WalletAddressesService } from '../../api/generated';
import { WalletNetwork } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Field } from '../../ui/field/field';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Select } from '../../ui/select/select';
import { networkTexts } from './wallet-networks';

const addressMaxLength = 200;

interface AddressForm {
  network: WalletNetwork;
  address: string;
}

/** Adds a public address or key of a network to a Trezor account. */
@Component({
  selector: 'app-address-dialog',
  imports: [Alert, Button, Dialog, Field, FormField, FormRoot, Icon, InputFrame, Select],
  templateUrl: './address-dialog.html',
  styleUrl: './address-dialog.css',
})
export class AddressDialog {
  private readonly walletAddresses = inject(WalletAddressesService);

  readonly open = model(false);
  readonly accountId = input.required<string>();
  /** The account as the subtitle names it. */
  readonly accountName = input.required<string>();
  readonly added = output();
  /** The account no longer exists. */
  readonly gone = output();

  protected readonly networks = Object.values(WalletNetwork);
  protected readonly networkTexts = networkTexts;
  protected readonly failed = signal(false);

  private readonly model = signal<AddressForm>({ network: WalletNetwork.Bitcoin, address: '' });
  protected readonly bitcoin = computed(() => this.model().network === WalletNetwork.Bitcoin);

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.address, { message: 'Zadejte adresu.' });
      validate(path.address, ({ value }) =>
        value() !== '' && value().trim() === '' ? { kind: 'blank', message: 'Zadejte adresu.' } : undefined,
      );
      maxLength(path.address, addressMaxLength, { message: 'Adresa je příliš dlouhá.' });
    },
    {
      submission: {
        action: async (field) => {
          this.failed.set(false);
          const { network, address } = field().value();

          try {
            await firstValueFrom(this.walletAddresses.createWalletAddress(this.accountId(), { network, address }));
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
              this.open.set(false);
              this.gone.emit();
            } else this.failed.set(true);
            return undefined;
          }

          this.open.set(false);
          this.added.emit();
          return undefined;
        },
      },
    },
  );

  constructor() {
    // Every opening starts empty on the network last chosen.
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        this.form().reset({ network: this.model().network, address: '' });
        this.failed.set(false);
      });
    });
  }

  protected close(open: boolean): void {
    if (!open && !this.form().submitting()) this.open.set(false);
  }
}
