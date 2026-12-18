import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, model, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { AccountsService } from '../../api/generated';
import type { AccountItem } from '../../api/generated/model';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Field } from '../../ui/field/field';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { platformNames } from '../../investments/names';

const nameMaxLength = 100;

interface AccountForm {
  name: string;
}

/** Renames the account to the name the user gives. */
@Component({
  selector: 'app-rename-account-dialog',
  imports: [Button, Dialog, Field, FormField, FormRoot, InputFrame],
  template: `
    <app-dialog
      icon="pencil"
      heading="Přejmenovat účet"
      [open]="account() !== undefined"
      (openChange)="close($event)"
      [busy]="form().submitting()"
    >
      <span dialogSubtitle>{{ subtitle() }}</span>
      @if (account() !== undefined) {
        <form id="rename-account-form" [formRoot]="form">
          <app-field
            for="rename-account-name"
            label="Název účtu"
            [required]="true"
            [error]="form.name().touched() && form.name().invalid() ? form.name().errors()[0]?.message : undefined"
          >
            <app-input-frame icon="wallet">
              <input
                id="rename-account-name"
                type="text"
                autocomplete="off"
                [formField]="form.name"
                [attr.aria-invalid]="form.name().touched() && form.name().invalid()"
                aria-describedby="rename-account-name-message"
              />
            </app-input-frame>
          </app-field>
        </form>
      }
      <button
        dialogActions
        appButton
        type="button"
        icon="x"
        [disabled]="form().submitting()"
        (click)="account.set(undefined)"
      >
        Zrušit
      </button>
      <button
        dialogActions
        appButton
        type="submit"
        form="rename-account-form"
        variant="primary"
        icon="device-floppy"
        [busy]="form().submitting()"
        [disabled]="form().submitting()"
      >
        Uložit
      </button>
    </app-dialog>
  `,
})
export class RenameAccountDialog {
  private readonly accountsService = inject(AccountsService);

  readonly account = model<AccountItem | undefined>();
  readonly renamed = output<AccountItem>();

  protected readonly subtitle = computed(() => {
    const account = this.account();
    return account ? `${platformNames[account.platform]} · ${account.name}` : '';
  });

  private readonly model = signal<AccountForm>({ name: '' });

  protected readonly form = form(
    this.model,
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
          const account = this.account();
          if (account === undefined) return undefined;
          let renamed: AccountItem;
          try {
            renamed = await firstValueFrom(
              this.accountsService.renameAccount(account.id, { name: field().value().name }),
            );
          } catch (error) {
            const message =
              error instanceof HttpErrorResponse && error.status === 409
                ? 'Účet s tímto názvem už existuje.'
                : error instanceof HttpErrorResponse && error.status === 404
                  ? 'Účet už neexistuje.'
                  : 'Účet se nepodařilo přejmenovat. Zkuste to znovu.';
            return { fieldTree: field.name, kind: 'server', message };
          }

          this.account.set(undefined);
          this.renamed.emit(renamed);
          return undefined;
        },
      },
    },
  );

  constructor() {
    effect(() => {
      const account = this.account();
      if (account === undefined) return;
      untracked(() => {
        this.form().reset({ name: account.name });
      });
    });
  }

  protected close(open: boolean): void {
    if (!open && !this.form().submitting()) this.account.set(undefined);
  }
}
