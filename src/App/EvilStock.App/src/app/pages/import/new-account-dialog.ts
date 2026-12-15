import { HttpErrorResponse } from '@angular/common/http';
import { Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { AccountsService } from '../../api/generated';
import type { AccountItem, Platform } from '../../api/generated/model';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Field } from '../../ui/field/field';
import { InputFrame } from '../../ui/input-frame/input-frame';

const nameMaxLength = 100;

interface AccountForm {
  name: string;
}

/** Creates an account of the platform under the name the user gives. */
@Component({
  selector: 'app-new-account-dialog',
  imports: [Button, Dialog, Field, FormField, FormRoot, InputFrame],
  template: `
    <app-dialog
      icon="wallet"
      [heading]="'Nový účet ' + platformName()"
      [open]="open()"
      (openChange)="close($event)"
      [busy]="form().submitting()"
    >
      @if (open()) {
        <form id="new-account-form" [formRoot]="form">
          <app-field
            for="new-account-name"
            label="Název účtu"
            hint="Název uvidíte ve výběru portfolií a v historii importů."
            [required]="true"
            [error]="form.name().touched() && form.name().invalid() ? form.name().errors()[0]?.message : undefined"
          >
            <app-input-frame icon="wallet">
              <input
                id="new-account-name"
                type="text"
                autocomplete="off"
                [placeholder]="placeholder()"
                [formField]="form.name"
                [attr.aria-invalid]="form.name().touched() && form.name().invalid()"
                aria-describedby="new-account-name-message"
              />
            </app-input-frame>
          </app-field>
        </form>
      }
      <button dialogActions appButton type="button" icon="x" [disabled]="form().submitting()" (click)="open.set(false)">
        Zrušit
      </button>
      <button
        dialogActions
        appButton
        type="submit"
        form="new-account-form"
        variant="primary"
        icon="plus"
        [busy]="form().submitting()"
        [disabled]="form().submitting()"
      >
        Založit účet
      </button>
    </app-dialog>
  `,
})
export class NewAccountDialog {
  private readonly accountsService = inject(AccountsService);

  readonly platform = input.required<Platform>();
  readonly platformName = input.required<string>();
  readonly placeholder = input('');
  readonly open = model(false);
  readonly created = output<AccountItem>();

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
          let account: AccountItem;
          try {
            account = await firstValueFrom(
              this.accountsService.createAccount({ platform: this.platform(), name: field().value().name }),
            );
          } catch (error) {
            const message =
              error instanceof HttpErrorResponse && error.status === 409
                ? 'Účet s tímto názvem už existuje.'
                : 'Účet se nepodařilo založit. Zkuste to znovu.';
            return { fieldTree: field.name, kind: 'server', message };
          }

          this.open.set(false);
          this.created.emit(account);
          return undefined;
        },
      },
    },
  );

  constructor() {
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        this.form().reset({ name: '' });
      });
    });
  }

  protected close(open: boolean): void {
    if (!open && !this.form().submitting()) this.open.set(false);
  }
}
