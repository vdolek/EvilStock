import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, output, signal } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import {
  AccountsService,
  ShareEntriesService,
  listAccountsResource,
  listShareEntriesResource,
} from '../../api/generated';
import type { AccountItem, ShareEntryItem } from '../../api/generated/model';
import { Platform, ShareEntryKind } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { DateInput } from '../../ui/date-input/date-input';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { Field } from '../../ui/field/field';
import { formatCount, formatDay, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Private } from '../../ui/private/private';
import { Segmented } from '../../ui/segmented/segmented';
import type { SegmentedOption } from '../../ui/segmented/segmented';
import { Select } from '../../ui/select/select';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { firstDay, pragueDay } from '../overview/period';

const nameMaxLength = 100;
const maxQuantity = 1_000_000;
const maxDecimals = 6;
const dollars = new Intl.NumberFormat('cs-CZ', { minimumFractionDigits: 2, maximumFractionDigits: maxDecimals });

interface EntryForm {
  accountId: string;
  day: string;
  quantity: string;
  price: string;
  fee: string;
}

interface AccountForm {
  name: string;
}

const kinds: readonly SegmentedOption<ShareEntryKind>[] = [
  { value: ShareEntryKind.Vesting, label: 'Přidělení' },
  { value: ShareEntryKind.Sale, label: 'Prodej' },
];

/** A whole number of shares typed by the user, or undefined. */
export function parseQuantity(text: string): number | undefined {
  const trimmed = text.replace(/\s/g, '');
  if (!/^\d+$/.test(trimmed)) return undefined;
  const quantity = Number(trimmed);
  return quantity >= 1 && quantity <= maxQuantity ? quantity : undefined;
}

/** An amount in dollars with a decimal comma or point and at most 6 decimals, or undefined. */
export function parseDollars(text: string): number | undefined {
  const amount = text.replace(/\s/g, '').replace(',', '.');
  if (!/^\d+(?:\.\d+)?$/.test(amount)) return undefined;
  const point = amount.indexOf('.');
  if (point >= 0 && amount.length - point - 1 > maxDecimals) return undefined;
  return Number(amount) <= maxQuantity ? Number(amount) : undefined;
}

/** An amount parsed by `parseDollars` in exact millionths of a dollar, or undefined. */
export function dollarMicros(text: string): bigint | undefined {
  if (parseDollars(text) === undefined) return undefined;
  const [whole = '0', fraction = ''] = text.replace(/\s/g, '').replace(',', '.').split('.');
  return BigInt(whole + fraction.padEnd(maxDecimals, '0'));
}

/** Today in Prague, read anew so that a page left open past midnight accepts the new day. */
function today(): string {
  return pragueDay(new Date());
}

const dayMessage = 'Zadejte den mezi 1. 1. 2000 a dneškem.';
const priceMessage = 'Zadejte kladnou cenu do milionu s nejvýš 6 desetinnými místy.';
const feeMessage = 'Zadejte poplatek do milionu s nejvýš 6 desetinnými místy.';
const feeAboveProceedsMessage = 'Poplatek musí být menší než výnos prodeje.';

/** An entry the server did not save. */
interface Refusal {
  title: string;
  reason: string;
}

@Component({
  selector: 'app-employee-shares',
  imports: [
    Alert,
    Badge,
    Button,
    Card,
    DataList,
    DateInput,
    EmptyState,
    Field,
    FormField,
    FormRoot,
    Icon,
    InputFrame,
    Private,
    Segmented,
    Select,
    StatTile,
  ],
  templateUrl: './employee-shares.html',
  styleUrl: './employee-shares.css',
})
export class EmployeeShares {
  private readonly accountsService = inject(AccountsService);
  private readonly shares = inject(ShareEntriesService);

  /** After every entry or delete the server saved. */
  readonly changed = output();

  protected readonly kinds = kinds;
  protected readonly kind = signal<ShareEntryKind>(ShareEntryKind.Vesting);
  protected readonly sale = computed(() => this.kind() === ShareEntryKind.Sale);
  protected readonly today = today;
  protected readonly firstDay = firstDay;

  protected readonly accounts = listAccountsResource();
  protected readonly ibiAccounts = computed(() =>
    (this.accounts.hasValue() ? this.accounts.value() : []).filter((account) => account.platform === Platform.Ibi),
  );
  protected readonly addingAccount = signal(false);

  /** Why the server refused the last entry. */
  protected readonly refused = signal<Refusal | undefined>(undefined);
  /** The entry whose delete waits for a confirmation. */
  protected readonly confirming = signal<string | undefined>(undefined);
  protected readonly deleting = signal(false);
  /** Why the server refused the last delete. */
  protected readonly deleteRefused = signal<string | undefined>(undefined);

  private readonly model = signal<EntryForm>({ accountId: '', day: today(), quantity: '', price: '', fee: '' });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.accountId, { message: 'Vyberte účet.' });
      validate(path.day, ({ value }) =>
        value() === '' || value() < firstDay || value() > today() ? { kind: 'day', message: dayMessage } : undefined,
      );
      validate(path.quantity, ({ value }) =>
        parseQuantity(value()) === undefined
          ? { kind: 'quantity', message: 'Zadejte celé kladné číslo do milionu.' }
          : undefined,
      );
      validate(path.price, ({ value }) =>
        this.sale() && !(parseDollars(value()) ?? 0) ? { kind: 'price', message: priceMessage } : undefined,
      );
      validate(path.fee, ({ value, valueOf }) => {
        if (!this.sale() || value().trim() === '') return undefined;
        const fee = dollarMicros(value());
        if (fee === undefined) return { kind: 'fee', message: feeMessage };
        const quantity = parseQuantity(valueOf(path.quantity));
        const price = dollarMicros(valueOf(path.price));
        return quantity !== undefined && price !== undefined && fee >= BigInt(quantity) * price
          ? { kind: 'fee', message: feeAboveProceedsMessage }
          : undefined;
      });
    },
    {
      submission: {
        action: async (field) => {
          const entry = field().value();
          this.refused.set(undefined);
          try {
            await firstValueFrom(this.send(entry));
          } catch (error) {
            const refusal = refusalOf(error);
            this.refused.set(refusal ?? unknownOutcome);
            if (refusal === undefined) this.entries.reload();
            return undefined;
          }

          field().reset({ accountId: this.model().accountId, day: today(), quantity: '', price: '', fee: '' });
          this.entries.reload();
          this.changed.emit();
          return undefined;
        },
      },
    },
  );

  private readonly accountId = computed(() => this.model().accountId || undefined);
  protected readonly entries = listShareEntriesResource(this.accountId);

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
              this.accountsService.createAccount({ platform: Platform.Ibi, name: field().value().name }),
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
    // The first IBI account is chosen until the user chooses.
    effect(() => {
      const first = this.ibiAccounts().at(0);
      if (first && this.model().accountId === '') this.form.accountId().value.set(first.id);
    });
  }

  protected chooseKind(kind: ShareEntryKind): void {
    this.kind.set(kind);
    this.refused.set(undefined);
  }

  protected chooseDay(day: string): void {
    this.form.day().value.set(day);
    this.form.day().markAsTouched();
  }

  protected confirm(entryId: string): void {
    this.deleteRefused.set(undefined);
    this.confirming.set(entryId);
  }

  protected async deleteEntry(entryId: string): Promise<void> {
    if (this.deleting()) return;
    this.deleting.set(true);
    let deleted = false;
    try {
      await firstValueFrom(this.shares.deleteShareEntry(this.model().accountId, entryId));
      deleted = true;
    } catch (error) {
      this.deleteRefused.set(detailOf(error) ?? 'Zápis se nepodařilo smazat. Zkuste to znovu.');
    } finally {
      this.deleting.set(false);
      this.confirming.set(undefined);
    }
    this.entries.reload();
    if (deleted) this.changed.emit();
  }

  protected accountLabel(account: AccountItem): string {
    return `IBI · ${account.name}`;
  }

  protected entryCount(count: number): string {
    return `${formatCount(count)} ${plural(count, 'zápis', 'zápisy', 'zápisů')}`;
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

  private send(entry: EntryForm) {
    const day = entry.day;
    const quantity = parseQuantity(entry.quantity) ?? 0;
    if (!this.sale()) return this.shares.createShareVesting(entry.accountId, { day, quantity });
    return this.shares.createShareSale(entry.accountId, {
      day,
      quantity,
      pricePerShare: parseDollars(entry.price) ?? 0,
      fee: entry.fee.trim() === '' ? 0 : (parseDollars(entry.fee) ?? 0),
    });
  }
}

/** The reason the server gave for a refusal it explains. */
function detailOf(error: unknown): string | undefined {
  if (!(error instanceof HttpErrorResponse)) return undefined;
  if (error.status === 404) return 'Účet nebo zápis už neexistuje.';
  const detail: unknown = (error.error as { detail?: unknown } | null)?.detail;
  return error.status === 409 && typeof detail === 'string' ? detail : undefined;
}

const unknownOutcome: Refusal = {
  title: 'Zápis se možná neuložil.',
  reason: 'Spojení se serverem selhalo. Před dalším zápisem zkontrolujte seznam zápisů.',
};

/** Messages of the fields a 400 answer names. */
const fieldMessages: Readonly<Record<string, string>> = {
  accountId: 'Účet není účet IBI.',
  Day: dayMessage,
  PricePerShare: priceMessage,
  Fee: `${feeAboveProceedsMessage} ${feeMessage}`,
};

/** Why the server refused the entry, or undefined when it is unknown whether it was saved. */
function refusalOf(error: unknown): Refusal | undefined {
  if (!(error instanceof HttpErrorResponse) || error.status < 400 || error.status >= 500) return undefined;
  const title = 'Zápis odmítnut, nic se neuložilo.';
  if (error.status === 409) return { title, reason: detailOf(error) ?? 'Účet by držel víc než milion akcií.' };
  if (error.status === 400) {
    const errors: unknown = (error.error as { errors?: unknown } | null)?.errors;
    const key = typeof errors === 'object' && errors !== null ? Object.keys(errors).at(0) : undefined;
    const reason = key === undefined ? undefined : fieldMessages[key];
    return { title, reason: reason ?? 'Server zápis odmítl.' };
  }
  return { title, reason: detailOf(error) ?? 'Server zápis odmítl.' };
}
