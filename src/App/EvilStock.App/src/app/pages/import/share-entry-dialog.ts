import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { ShareEntriesService } from '../../api/generated';
import { ShareEntryKind } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { DateInput } from '../../ui/date-input/date-input';
import { Dialog } from '../../ui/dialog/dialog';
import { Field } from '../../ui/field/field';
import { formatExactQuantity } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Private } from '../../ui/private/private';
import { Segmented } from '../../ui/segmented/segmented';
import type { SegmentedOption } from '../../ui/segmented/segmented';
import { pragueDay } from '../../ui/calendar/day';
import { firstDay } from '../../investments/period';

const maxQuantity = 1_000_000;
const maxDecimals = 6;

interface EntryForm {
  accountId: string;
  day: string;
  quantity: string;
  price: string;
  fee: string;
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

/** A number of sold shares, which may be a fraction left by a split, or undefined. */
export function parseSoldQuantity(text: string): number | undefined {
  const quantity = parseDollars(text);
  return quantity === 0 ? undefined : quantity;
}

/** An amount in the stock's currency with a decimal comma or point and at most 6 decimals, or undefined. */
export function parseDollars(text: string): number | undefined {
  const amount = text.replace(/\s/g, '').replace(',', '.');
  if (!/^\d+(?:\.\d+)?$/.test(amount)) return undefined;
  const point = amount.indexOf('.');
  if (point >= 0 && amount.length - point - 1 > maxDecimals) return undefined;
  return Number(amount) <= maxQuantity ? Number(amount) : undefined;
}

/** An amount parsed by `parseDollars` in exact millionths of the currency, or undefined. */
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
const soldQuantityMessage = 'Zadejte kladné číslo do milionu s nejvýš 6 desetinnými místy.';
const priceMessage = 'Zadejte kladnou cenu do milionu s nejvýš 6 desetinnými místy.';
const feeMessage = 'Zadejte poplatek do milionu s nejvýš 6 desetinnými místy.';
const feeAboveProceedsMessage = 'Poplatek musí být menší než výnos prodeje.';

/** An entry the server did not save. */
interface Refusal {
  title: string;
  reason: string;
}

/** Records a vesting or a sale of the account's shares. */
@Component({
  selector: 'app-share-entry-dialog',
  imports: [Alert, Button, DateInput, Dialog, Field, FormField, FormRoot, Icon, InputFrame, Private, Segmented],
  templateUrl: './share-entry-dialog.html',
  styleUrl: './share-entry-dialog.css',
})
export class ShareEntryDialog {
  private readonly shares = inject(ShareEntriesService);

  readonly open = model(false);
  readonly accountId = input.required<string>();
  /** The account as its subtitle names it. */
  readonly accountName = input.required<string>();
  /** The currency the stock is quoted in, of the sale price and fee. */
  readonly currency = input.required<string>();
  /** The shares the account holds; none while they load. */
  readonly held = input<number>();
  /** After an entry the server saved, or one it may have saved. */
  readonly changed = output<boolean>();

  protected readonly kinds = kinds;
  protected readonly kind = signal<ShareEntryKind>(ShareEntryKind.Vesting);
  protected readonly sale = computed(() => this.kind() === ShareEntryKind.Sale);
  protected readonly today = today;
  protected readonly firstDay = firstDay;
  protected readonly formatExactQuantity = formatExactQuantity;

  /** Why the server refused the last entry. */
  protected readonly refused = signal<Refusal | undefined>(undefined);

  private readonly model = signal<EntryForm>({ accountId: '', day: today(), quantity: '', price: '', fee: '' });

  protected readonly form = form(
    this.model,
    (path) => {
      validate(path.day, ({ value }) =>
        value() === '' || value() < firstDay || value() > today() ? { kind: 'day', message: dayMessage } : undefined,
      );
      validate(path.quantity, ({ value }) => {
        if (this.sale()) {
          return parseSoldQuantity(value()) === undefined
            ? { kind: 'quantity', message: soldQuantityMessage }
            : undefined;
        }

        return parseQuantity(value()) === undefined
          ? { kind: 'quantity', message: 'Zadejte celé kladné číslo do milionu.' }
          : undefined;
      });
      validate(path.price, ({ value }) =>
        this.sale() && !(parseDollars(value()) ?? 0) ? { kind: 'price', message: priceMessage } : undefined,
      );
      validate(path.fee, ({ value, valueOf }) => {
        if (!this.sale() || value().trim() === '') return undefined;
        const fee = dollarMicros(value());
        if (fee === undefined) return { kind: 'fee', message: feeMessage };
        const quantity = dollarMicros(valueOf(path.quantity));
        const price = dollarMicros(valueOf(path.price));
        // Both factors are in millionths.
        return quantity !== undefined && price !== undefined && fee * 1_000_000n >= quantity * price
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
            if (refusal === undefined) this.changed.emit(false);
            return undefined;
          }

          this.open.set(false);
          this.changed.emit(true);
          return undefined;
        },
      },
    },
  );

  constructor() {
    // Every opening starts with an empty vesting of today.
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        this.kind.set(ShareEntryKind.Vesting);
        this.form().reset({ accountId: this.accountId(), day: today(), quantity: '', price: '', fee: '' });
        this.refused.set(undefined);
      });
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

  protected close(open: boolean): void {
    if (!open && !this.form().submitting()) this.open.set(false);
  }

  private send(entry: EntryForm) {
    const day = entry.day;
    if (!this.sale()) {
      return this.shares.createShareVesting(entry.accountId, { day, quantity: parseQuantity(entry.quantity) ?? 0 });
    }

    return this.shares.createShareSale(entry.accountId, {
      day,
      quantity: parseSoldQuantity(entry.quantity) ?? 0,
      pricePerShare: parseDollars(entry.price) ?? 0,
      fee: entry.fee.trim() === '' ? 0 : (parseDollars(entry.fee) ?? 0),
    });
  }
}

/** The reason the server gave for a refusal it explains. */
export function detailOf(error: unknown): string | undefined {
  if (!(error instanceof HttpErrorResponse)) return undefined;
  if (error.status === 404) return 'Účet nebo zápis už neexistuje.';
  const detail = (error.error as { detail?: unknown } | null)?.detail;
  return error.status === 409 && typeof detail === 'string' ? detail : undefined;
}

const unknownOutcome: Refusal = {
  title: 'Zápis se možná neuložil.',
  reason: 'Spojení se serverem selhalo. Před dalším zápisem zkontrolujte seznam zápisů.',
};

/** Messages of the fields a 400 answer names. */
const fieldMessages: Readonly<Record<string, string>> = {
  accountId: 'Účet není účet zaměstnaneckých akcií.',
  Day: dayMessage,
  Quantity: soldQuantityMessage,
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
