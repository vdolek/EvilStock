import { PortfolioNames } from '../../investments/names';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { form, FormField, FormRoot, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import {
  AccountsService,
  AnyCoinImportsService,
  PortuImportsService,
  RevolutImportsService,
  TrezorImportsService,
  listAccountsResource,
} from '../../api/generated';
import type {
  AccountItem,
  AnyCoinImportItem,
  PortuImportConfirmationItem,
  PortuImportItem,
  RevolutImportItem,
  TrezorImportItem,
} from '../../api/generated/model';
import { Platform } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Field } from '../../ui/field/field';
import { FileDrop } from '../../ui/file-drop/file-drop';
import { Segmented } from '../../ui/segmented/segmented';
import type { SegmentedOption } from '../../ui/segmented/segmented';
import { Select } from '../../ui/select/select';
import { NewAccountDialog } from './new-account-dialog';
import { PortuConfirm } from './portu-confirm';
import { UploadResult } from './upload-result';

const maxFileBytes = 5 * 1024 * 1024;
const maxTrezorFiles = 20;

interface UploadForm {
  accountId: string;
  files: readonly File[];
}

/** The file that is uploaded; an AnyCoin export goes to a Trezor account. */
export type UploadSource = 'Portu' | 'Revolut' | 'Trezor' | 'AnyCoin';

/** What the last upload ended with. */
export type Upload =
  | { kind: 'saved'; source: 'Portu'; item: PortuImportItem; account: string; files: number; finished: Date }
  | { kind: 'saved'; source: 'Revolut'; item: RevolutImportItem; account: string; files: number; finished: Date }
  | { kind: 'saved'; source: 'Trezor'; item: TrezorImportItem; account: string; files: number; finished: Date }
  | { kind: 'saved'; source: 'AnyCoin'; item: AnyCoinImportItem; account: string; files: number; finished: Date }
  | { kind: 'rejected'; reason: string }
  | { kind: 'failed' };

type SavedUpload = Extract<Upload, { kind: 'saved' }>;

/** A Portu file the server saves only with the user's confirmation. */
interface Unconfirmed {
  item: PortuImportConfirmationItem;
  accountId: string;
  file: File;
  subtitle: string;
}

interface SourceText {
  label: string;
  platform: Platform;
  subtitle: string;
  drop: string;
  pick: string;
  hint: string;
}

const sourceTexts: Record<UploadSource, SourceText> = {
  Portu: {
    label: 'Export Portu',
    platform: Platform.Portu,
    subtitle: 'Portfolia a fondy se založí podle souboru',
    drop: 'Přetáhněte sem export transakcí z Portu',
    pick: 'Vyberte export transakcí z Portu',
    hint: 'CSV za jeden účet, nejvýš 5 MB. Opakované nahrání nic nezdvojí.',
  },
  Revolut: {
    label: 'Výpis Revolut',
    platform: Platform.Revolut,
    subtitle: 'Mince a jejich portfolia se založí podle souboru',
    drop: 'Přetáhněte sem výpis kryptoměn z Revolutu',
    pick: 'Vyberte výpis kryptoměn z Revolutu',
    hint: 'CSV za jeden účet, nejvýš 5 MB. Opakované nahrání nic nezdvojí.',
  },
  Trezor: {
    label: 'Trezor Suite',
    platform: Platform.Trezor,
    subtitle: 'Mince a jejich portfolia se založí podle souborů',
    drop: 'Přetáhněte sem exporty transakcí z Trezor Suite',
    pick: 'Vyberte exporty transakcí z Trezor Suite',
    hint: `CSV za každý účet sítě, až ${String(maxTrezorFiles)} souborů po 5 MB. Opakované nahrání nic nezdvojí.`,
  },
  AnyCoin: {
    label: 'AnyCoin',
    platform: Platform.Trezor,
    subtitle: 'Nákupy se spárují s příchody do peněženky',
    drop: 'Přetáhněte sem export obchodů z AnyCoinu',
    pick: 'Vyberte export obchodů z AnyCoinu',
    hint: 'CSV nákupů poslaných do Trezoru, nejvýš 5 MB. Opakované nahrání nic nezdvojí.',
  },
};

const platformNames: Partial<Record<Platform, string>> = {
  [Platform.Portu]: 'Portu',
  [Platform.Revolut]: 'Revolut',
  [Platform.Trezor]: 'Trezor',
};

@Component({
  selector: 'app-account-upload',
  imports: [
    Alert,
    Button,
    Card,
    Field,
    FileDrop,
    FormField,
    FormRoot,
    NewAccountDialog,
    PortuConfirm,
    Segmented,
    Select,
    UploadResult,
  ],
  templateUrl: './account-upload.html',
  styleUrl: './account-upload.css',
})
export class AccountUpload {
  private readonly injector = inject(Injector);
  private readonly accountsService = inject(AccountsService);
  private readonly portuImports = inject(PortuImportsService);
  private readonly revolutImports = inject(RevolutImportsService);
  private readonly trezorImports = inject(TrezorImportsService);
  private readonly anyCoinImports = inject(AnyCoinImportsService);

  /** The files the page takes; more than one offers a choice. */
  readonly sources = input.required<readonly UploadSource[]>();

  /** After every upload that reached the server. */
  readonly uploaded = output();
  /** After the user created an account. */
  readonly accountAdded = output();

  protected readonly options = computed<readonly SegmentedOption<UploadSource>[]>(() =>
    this.sources().map((value) => ({ value, label: sourceTexts[value].label })),
  );
  protected readonly source = linkedSignal(() => this.sources()[0] ?? 'Portu');
  protected readonly text = computed(() => sourceTexts[this.source()]);
  protected readonly platformName = computed(() => platformNames[this.text().platform] ?? '');

  protected readonly accounts = listAccountsResource();
  protected readonly sourceAccounts = computed(() =>
    (this.accounts.hasValue() ? this.accounts.value() : []).filter(
      (account) => account.platform === this.text().platform,
    ),
  );

  /** The platform's only account needs no choice; the card names it. */
  protected readonly soleAccount = computed(() => {
    const accounts = this.sourceAccounts();
    return accounts.length === 1 ? accounts[0] : undefined;
  });
  protected readonly subtitle = computed(() => {
    const sole = this.soleAccount();
    return sole ? `Do účtu ${sole.name}` : this.text().subtitle;
  });
  private readonly names = computed(() => new PortfolioNames(this.accounts.hasValue() ? this.accounts.value() : []));

  protected readonly maxFileBytes = maxFileBytes;
  protected readonly maxFiles = computed(() => (this.source() === 'Trezor' ? maxTrezorFiles : 1));
  protected readonly upload = signal<Upload | undefined>(undefined);
  protected readonly unconfirmed = signal<Unconfirmed | undefined>(undefined);
  protected readonly confirming = signal(false);
  protected readonly addingAccount = signal(false);

  private readonly accountSelect = viewChild<ElementRef<HTMLSelectElement>>('accountSelect');

  private readonly model = signal<UploadForm>({ accountId: '', files: [] });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.accountId, { message: 'Vyberte účet.' });
      validate(path.files, ({ value }) =>
        value().length === 0 ? { kind: 'required', message: 'Vyberte soubor.' } : undefined,
      );
    },
    {
      submission: {
        action: async (field) => {
          const { accountId, files } = field().value();
          if (files.length === 0) return undefined;
          this.upload.set(undefined);

          await this.store(accountId, files, false);
          return undefined;
        },
      },
    },
  );

  protected accountCreated(account: AccountItem): void {
    this.accounts.reload();
    this.form.accountId().value.set(account.id);
    this.accountAdded.emit();
  }

  /** Uploads the files, shows how it ended and clears them once saved. */
  private async store(accountId: string, files: readonly File[], acceptMissing: boolean): Promise<void> {
    const account = this.accountName(accountId);
    try {
      this.upload.set(await this.send(accountId, files, account, acceptMissing));
      this.form().reset({ accountId, files: [] });
    } catch (error) {
      const confirmation = confirmationOf(error);
      const file = files.at(0);
      if (confirmation && file) {
        const name = this.sourceAccounts().find((candidate) => candidate.id === accountId)?.name ?? account;
        const subtitle = `Portu · ${name} · ${file.name}`;
        this.unconfirmed.set({ item: confirmation, accountId, file, subtitle });
        return;
      }
      const reason = problemOf(error);
      this.upload.set(reason === undefined ? { kind: 'failed' } : { kind: 'rejected', reason });
      if (!(error instanceof HttpErrorResponse && error.status > 0)) return;
    }

    this.uploaded.emit();
  }

  protected async confirmUpload({ accountId, file }: Unconfirmed): Promise<void> {
    this.confirming.set(true);
    await this.store(accountId, [file], true);
    this.confirming.set(false);
    this.unconfirmed.set(undefined);
  }

  /** Sends the files to the chosen source. */
  private async send(
    accountId: string,
    files: readonly File[],
    account: string,
    acceptMissing: boolean,
  ): Promise<SavedUpload> {
    const [file] = files as [File];
    switch (this.source()) {
      case 'Portu': {
        const item = await firstValueFrom(this.portuImports.createPortuImport(accountId, { file, acceptMissing }));
        return { kind: 'saved', source: 'Portu', item, account, files: files.length, finished: new Date() };
      }
      case 'Revolut': {
        const item = await firstValueFrom(this.revolutImports.createRevolutImport(accountId, { file }));
        return { kind: 'saved', source: 'Revolut', item, account, files: files.length, finished: new Date() };
      }
      case 'Trezor': {
        const item = await firstValueFrom(this.trezorImports.createTrezorImport(accountId, { files: [...files] }));
        return { kind: 'saved', source: 'Trezor', item, account, files: files.length, finished: new Date() };
      }
      case 'AnyCoin': {
        const item = await firstValueFrom(this.anyCoinImports.createAnyCoinImport(accountId, { file }));
        return { kind: 'saved', source: 'AnyCoin', item, account, files: files.length, finished: new Date() };
      }
    }
  }

  constructor() {
    // The first account of the platform is chosen until the user chooses one that exists.
    effect(() => {
      // A reload after a new account still holds the list without it.
      if (!this.accounts.hasValue() || this.accounts.isLoading()) return;
      const accounts = this.sourceAccounts();
      if (accounts.some((account) => account.id === this.model().accountId)) return;
      this.form.accountId().value.set(accounts.at(0)?.id ?? '');
    });
  }

  /** Reads the accounts again after another card changed them. */
  reloadAccounts(): void {
    this.accounts.reload();
  }

  /** Another platform takes another account and file. */
  protected chooseSource(source: UploadSource): void {
    if (source === this.source()) return;
    const platform = sourceTexts[source].platform;
    const sameAccounts = platform === this.text().platform;
    this.source.set(source);
    this.form().reset({ accountId: sameAccounts ? this.model().accountId : '', files: [] });
    this.addingAccount.set(false);
    this.upload.set(undefined);
  }

  protected chooseFiles(files: readonly File[]): void {
    this.form.files().value.set(files);
    this.form.files().markAsTouched();
  }

  protected dismissUpload(): void {
    this.unconfirmed.set(undefined);
  }

  protected closeResult(): void {
    this.upload.set(undefined);
  }

  /** Clears the result and offers the form for the file of another account. */
  protected uploadAnother(): void {
    this.upload.set(undefined);
    // The open dialog makes the page inert until it is gone.
    afterNextRender(
      () => {
        this.accountSelect()?.nativeElement.focus();
      },
      { injector: this.injector },
    );
  }

  protected accountLabel(account: AccountItem): string {
    return this.names().account(account.platform, account.name);
  }

  private accountName(accountId: string): string {
    const account = this.sourceAccounts().find((candidate) => candidate.id === accountId);
    return account ? this.accountLabel(account) : this.platformName();
  }
}

/** What the server asks to confirm. */
function confirmationOf(error: unknown): PortuImportConfirmationItem | undefined {
  if (!(error instanceof HttpErrorResponse) || error.status !== 409) return undefined;
  const body = error.error as PortuImportConfirmationItem | null;
  return body && body.missingRows > 0 ? body : undefined;
}

/** The reason the server gave for refusing the file. */
function problemOf(error: unknown): string | undefined {
  if (!(error instanceof HttpErrorResponse)) return undefined;
  if (error.status === 404) return 'Účet už neexistuje.';
  if (error.status === 413) return 'Soubor je větší než 5 MB.';
  if (error.status !== 400) return undefined;
  const errors: unknown = (error.error as { errors?: unknown } | null)?.errors;
  if (typeof errors !== 'object' || errors === null) return 'Server soubor odmítl.';
  const first = Object.values(errors as Record<string, unknown>).flat()[0];
  return typeof first === 'string' ? first : 'Server soubor odmítl.';
}
