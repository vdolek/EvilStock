import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { AccountsService, StocksService } from '../../api/generated';
import type { AccountItem, StockItem, StockOfferItem } from '../../api/generated/model';
import { Platform } from '../../api/generated/model';
import { PortfolioNames } from '../../investments/names';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Field } from '../../ui/field/field';
import { Highlight } from '../../ui/highlight/highlight';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Spinner } from '../../ui/spinner/spinner';
import { freshRead } from '../../cache/api-cache';
import { StockStrip } from './stock-strip';

const nameMaxLength = 100;
const queryMinLength = 2;
const queryMaxLength = 64;
const searchDelay = 300;

interface NameForm {
  name: string;
}

/** The stock field: typing a search, checking a symbol at Yahoo, a verified stock, or a refusal. */
type StockState =
  | { step: 'search' }
  | { step: 'verifying'; symbol: string }
  | { step: 'verified'; stock: StockItem }
  | { step: 'refused'; symbol: string; message: string };

/** The answer of the last search: offers, or that Yahoo did not answer. */
type SearchAnswer = { query: string; offers: StockOfferItem[] } | { query: string; unavailable: true };

const unavailableMessage = 'Yahoo Finance teď neodpovídá, akcii nejde vyhledat ani ověřit.';

/** Why Yahoo did not verify the symbol. */
export function stockRefusal(error: unknown, symbol: string): string {
  if (!(error instanceof HttpErrorResponse)) return unavailableMessage;
  if (error.status === 422) {
    const detail: unknown = (error.error as { detail?: unknown } | null)?.detail;
    if (typeof detail === 'string') return detail;
  }
  if (error.status === 404 || error.status === 400) return `Yahoo akcii ${symbol} nezná nebo k ní nemá ceny.`;
  return unavailableMessage;
}

/** Creates an employee shares account holding one stock found and verified at Yahoo Finance. */
@Component({
  selector: 'app-share-account-dialog',
  imports: [Alert, Badge, Button, Dialog, Field, FormField, FormRoot, Highlight, Icon, InputFrame, Spinner, StockStrip],
  templateUrl: './share-account-dialog.html',
  styleUrl: './share-account-dialog.css',
})
export class ShareAccountDialog {
  private readonly accounts = inject(AccountsService);
  private readonly stocks = inject(StocksService);

  readonly open = model(false);
  readonly created = output<AccountItem>();

  protected readonly query = signal('');
  protected readonly searching = signal(false);
  protected readonly answer = signal<SearchAnswer | undefined>(undefined);
  /** The highlighted offer. */
  protected readonly active = signal(0);
  protected readonly state = signal<StockState>({ step: 'search' });
  /** Why the server refused the account. */
  protected readonly refused = signal<string | undefined>(undefined);

  protected readonly offers = computed(() => {
    const answer = this.answer();
    return answer !== undefined && 'offers' in answer ? answer.offers : [];
  });
  protected readonly verified = computed(() => {
    const state = this.state();
    return state.step === 'verified' ? state.stock : undefined;
  });
  /** The names of the accounts as shown. */
  readonly names = input.required<PortfolioNames>();
  /** The accounts already holding the verified stock, as `Portu · Klasický`. */
  protected readonly holders = computed(() =>
    (this.verified()?.heldIn ?? []).map((holder) => this.names().account(holder.platform, holder.account)),
  );

  private searchTimer: ReturnType<typeof setTimeout> | undefined;
  /** Counts searches and checks so that a late answer of an older one is dropped. */
  private sequence = 0;
  /** The name the dialog filled in, replaced by the next verified stock unless the user changed it. */
  private filledName = '';

  private readonly model = signal<NameForm>({ name: '' });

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
          const stock = this.verified();
          if (stock === undefined) return undefined;
          this.refused.set(undefined);
          let account: AccountItem;
          try {
            account = await firstValueFrom(
              this.accounts.createAccount({
                platform: Platform.EmployeeShares,
                name: field().value().name,
                shareSymbol: stock.symbol,
              }),
            );
          } catch (error) {
            if (error instanceof HttpErrorResponse && error.status === 409)
              return { fieldTree: field.name, kind: 'server', message: 'Účet s tímto názvem už existuje.' };
            this.refused.set(
              error instanceof HttpErrorResponse && (error.status === 422 || error.status === 503)
                ? stockRefusal(error, stock.symbol)
                : 'Účet se nepodařilo založit. Zkuste to znovu.',
            );
            return undefined;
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
        this.reset();
        this.form().reset({ name: '' });
        this.filledName = '';
        this.refused.set(undefined);
      });
    });
  }

  protected type(event: Event): void {
    if (!(event.target instanceof HTMLInputElement)) return;
    this.query.set(event.target.value);
    this.state.set({ step: 'search' });
    this.search();
  }

  protected keydown(event: KeyboardEvent): void {
    const offers = this.offers();
    if (event.key === 'ArrowDown' && offers.length > 0) {
      event.preventDefault();
      this.active.set((this.active() + 1) % offers.length);
    } else if (event.key === 'ArrowUp' && offers.length > 0) {
      event.preventDefault();
      this.active.set((this.active() - 1 + offers.length) % offers.length);
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const typed = this.query().trim();
      // Offers of an older query still show while the new search runs; Enter then takes what is typed.
      const offer = this.answer()?.query === typed ? offers.at(this.active()) : undefined;
      if (offer !== undefined) void this.choose(offer.symbol);
      else if (typed.length > 0) void this.choose(typed.toUpperCase());
    } else if (event.key === 'Escape' && this.answer() !== undefined) {
      // Closes the offers, not the dialog.
      event.preventDefault();
      this.clearSearch();
    }
  }

  protected clear(): void {
    this.query.set('');
    this.reset();
  }

  /** Back to the search with the chosen symbol typed in. */
  protected change(): void {
    const state = this.state();
    this.query.set(state.step === 'verified' ? state.stock.symbol : this.query());
    this.reset();
    this.search(0);
  }

  protected retry(): void {
    this.search(0);
  }

  protected async choose(symbol: string): Promise<void> {
    clearTimeout(this.searchTimer);
    const sequence = ++this.sequence;
    this.searching.set(false);
    this.answer.set(undefined);
    this.refused.set(undefined);
    this.state.set({ step: 'verifying', symbol });
    let stock: StockItem;
    try {
      stock = await firstValueFrom(this.stocks.getStock(symbol, { context: freshRead() }));
    } catch (error) {
      if (sequence === this.sequence) this.state.set({ step: 'refused', symbol, message: stockRefusal(error, symbol) });
      return;
    }
    if (sequence !== this.sequence) return;
    this.state.set({ step: 'verified', stock });
    const name = this.form.name().value();
    if (name === '' || name === this.filledName) {
      this.filledName = stock.name;
      this.form.name().value.set(stock.name);
    }
  }

  protected close(open: boolean): void {
    if (!open && !this.form().submitting()) this.open.set(false);
  }

  private search(delay = searchDelay): void {
    clearTimeout(this.searchTimer);
    const query = this.query().trim();
    if (query.length < queryMinLength) {
      this.clearSearch();
      return;
    }
    const sequence = ++this.sequence;
    this.searching.set(true);
    this.searchTimer = setTimeout(() => {
      void this.run(query.slice(0, queryMaxLength), sequence);
    }, delay);
  }

  private async run(query: string, sequence: number): Promise<void> {
    let answer: SearchAnswer;
    try {
      answer = { query, offers: await firstValueFrom(this.stocks.searchStocks({ query }, { context: freshRead() })) };
    } catch {
      answer = { query, unavailable: true };
    }
    if (sequence !== this.sequence) return;
    this.searching.set(false);
    this.active.set(0);
    this.answer.set(answer);
  }

  private clearSearch(): void {
    clearTimeout(this.searchTimer);
    this.sequence++;
    this.searching.set(false);
    this.answer.set(undefined);
  }

  private reset(): void {
    this.clearSearch();
    this.state.set({ step: 'search' });
    this.active.set(0);
  }

  protected readonly unavailableMessage = unavailableMessage;
}
