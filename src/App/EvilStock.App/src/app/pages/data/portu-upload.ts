import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, computed, effect, inject, output, signal, viewChild } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { AccountsService, PortuImportsService, listAccountsResource } from '../../api/generated';
import type { AccountItem, PortuImportItem } from '../../api/generated/model';
import { Platform } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Field } from '../../ui/field/field';
import { FileDrop } from '../../ui/file-drop/file-drop';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Select } from '../../ui/select/select';
import { UploadResult } from './upload-result';

const maxFileBytes = 5 * 1024 * 1024;
const nameMaxLength = 100;

interface UploadForm {
  accountId: string;
  file: File | null;
}

interface AccountForm {
  name: string;
}

/** What the last upload ended with. */
export type Upload =
  | { kind: 'saved'; item: PortuImportItem; account: string; finished: Date }
  | { kind: 'rejected'; reason: string }
  | { kind: 'failed' };

@Component({
  selector: 'app-portu-upload',
  imports: [Alert, Button, Card, Field, FileDrop, FormField, FormRoot, InputFrame, Select, UploadResult],
  templateUrl: './portu-upload.html',
  styleUrl: './portu-upload.css',
})
export class PortuUpload {
  private readonly accountsService = inject(AccountsService);
  private readonly imports = inject(PortuImportsService);

  /** After every upload that reached the server. */
  readonly uploaded = output();

  protected readonly accounts = listAccountsResource();
  protected readonly portuAccounts = computed(() =>
    (this.accounts.hasValue() ? this.accounts.value() : []).filter((account) => account.platform === Platform.Portu),
  );

  protected readonly maxFileBytes = maxFileBytes;
  protected readonly upload = signal<Upload | undefined>(undefined);
  protected readonly addingAccount = signal(false);

  private readonly accountSelect = viewChild.required<ElementRef<HTMLSelectElement>>('accountSelect');

  private readonly model = signal<UploadForm>({ accountId: '', file: null });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.accountId, { message: 'Vyberte účet.' });
      validate(path.file, ({ value }) =>
        value() === null ? { kind: 'required', message: 'Vyberte soubor.' } : undefined,
      );
    },
    {
      submission: {
        action: async (field) => {
          const { accountId, file } = field().value();
          if (file === null) return undefined;
          this.upload.set(undefined);

          try {
            const item = await firstValueFrom(this.imports.createPortuImport(accountId, { file }));
            this.upload.set({ kind: 'saved', item, account: this.accountName(accountId), finished: new Date() });
            field().reset({ accountId, file: null });
          } catch (error) {
            const reason = problemOf(error);
            this.upload.set(reason === undefined ? { kind: 'failed' } : { kind: 'rejected', reason });
            if (!(error instanceof HttpErrorResponse && error.status > 0)) return undefined;
          }

          this.uploaded.emit();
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
          let created: AccountItem;
          try {
            created = await firstValueFrom(
              this.accountsService.createAccount({ platform: Platform.Portu, name: field().value().name }),
            );
          } catch (error) {
            const message =
              error instanceof HttpErrorResponse && error.status === 409
                ? 'Účet s tímto názvem už existuje.'
                : 'Účet se nepodařilo založit. Zkuste to znovu.';
            return { fieldTree: field.name, kind: 'server', message };
          }

          this.accounts.reload();
          this.form.accountId().value.set(created.id);
          field().reset({ name: '' });
          this.addingAccount.set(false);
          return undefined;
        },
      },
    },
  );

  constructor() {
    // The first Portu account is chosen until the user chooses.
    effect(() => {
      const first = this.portuAccounts().at(0);
      if (first && this.model().accountId === '') this.form.accountId().value.set(first.id);
    });
  }

  protected chooseFile(file: File | undefined): void {
    this.form.file().value.set(file ?? null);
    this.form.file().markAsTouched();
  }

  /** Clears the result and offers the form for the file of another account. */
  protected uploadAnother(): void {
    this.upload.set(undefined);
    this.accountSelect().nativeElement.focus();
  }

  protected accountLabel(account: AccountItem): string {
    return `Portu · ${account.name}`;
  }

  private accountName(accountId: string): string {
    const account = this.portuAccounts().find((candidate) => candidate.id === accountId);
    return account ? this.accountLabel(account) : 'Portu';
  }
}

/** The reason the server gave for refusing the file. */
function problemOf(error: unknown): string | undefined {
  if (!(error instanceof HttpErrorResponse)) return undefined;
  if (error.status === 404) return 'Účet už neexistuje.';
  if (error.status === 413) return 'Soubor je větší než 5 MB.';
  if (error.status !== 400) return undefined;
  const errors: unknown = (error.error as { errors?: unknown } | null)?.errors;
  if (typeof errors !== 'object' || errors === null) return 'Server soubor odmítl.';
  const first: unknown = Object.values(errors as Record<string, unknown>).flat()[0];
  return typeof first === 'string' ? first : 'Server soubor odmítl.';
}
