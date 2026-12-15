import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { SourceKeysService } from '../../api/generated';
import { KeySource } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Field } from '../../ui/field/field';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { PasswordToggle } from '../../ui/password-toggle/password-toggle';
import { sourceKeyTexts } from './source-key-texts';

const keyMaxLength = 200;
const nodeRealMaxLength = 128;
/** Printable ASCII without a space or a colon, which would break the Basic header. */
const trading212Part = /^[!-9;-~]*$/;
const nodeRealKey = /^[A-Za-z0-9]*$/;

interface KeyForm {
  apiKey: string;
  apiSecret: string;
}

type Failure = 'rejected' | 'unreachable' | 'no-encryption' | 'failed';

const failures: Partial<Record<number, Failure>> = { 409: 'no-encryption', 422: 'rejected', 502: 'unreachable' };

/** Asks for the key of a source and saves it once the source accepted it. */
@Component({
  selector: 'app-source-key-dialog',
  imports: [Alert, Button, Dialog, Field, FormField, FormRoot, Icon, InputFrame, PasswordToggle],
  templateUrl: './source-key-dialog.html',
  styleUrl: './source-key-dialog.css',
})
export class SourceKeyDialog {
  private readonly sourceKeys = inject(SourceKeysService);

  /** The source whose key is asked for; none keeps the dialog closed. */
  readonly source = model<KeySource | undefined>();
  /** Whether a key is saved, which the dialog replaces. */
  readonly replacing = input(false);
  readonly saved = output<KeySource>();

  protected readonly trading212 = computed(() => this.source() === KeySource.Trading212);
  protected readonly texts = computed(() => sourceKeyTexts[this.source() ?? KeySource.Trading212]);
  protected readonly failure = signal<Failure | undefined>(undefined);

  private readonly model = signal<KeyForm>({ apiKey: '', apiSecret: '' });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.apiKey, { message: 'Zadejte klíč API.' });
      maxLength(path.apiKey, keyMaxLength, { message: 'Klíč je příliš dlouhý.' });
      validate(path.apiKey, ({ value }) => {
        const key = value().trim();
        if (this.trading212())
          return trading212Part.test(key)
            ? undefined
            : { kind: 'format', message: 'Klíč nesmí obsahovat mezeru, dvojtečku ani diakritiku.' };
        if (key.length > nodeRealMaxLength) return { kind: 'length', message: 'Klíč je příliš dlouhý.' };
        return nodeRealKey.test(key)
          ? undefined
          : { kind: 'format', message: 'Klíč smí obsahovat jen písmena a číslice.' };
      });
      required(path.apiSecret, { message: 'Zadejte tajný klíč.', when: () => this.trading212() });
      maxLength(path.apiSecret, keyMaxLength, { message: 'Klíč je příliš dlouhý.' });
      validate(path.apiSecret, ({ value }) =>
        trading212Part.test(value().trim())
          ? undefined
          : { kind: 'format', message: 'Klíč nesmí obsahovat mezeru, dvojtečku ani diakritiku.' },
      );
    },
    {
      submission: {
        action: async (field) => {
          const source = this.source();
          if (source === undefined) return undefined;
          this.failure.set(undefined);
          const { apiKey, apiSecret } = field().value();

          try {
            await firstValueFrom(
              source === KeySource.Trading212
                ? this.sourceKeys.saveTrading212Key({ apiKey: apiKey.trim(), apiSecret: apiSecret.trim() })
                : this.sourceKeys.saveNodeRealKey({ apiKey: apiKey.trim() }),
            );
          } catch (error) {
            const status = error instanceof HttpErrorResponse ? error.status : 0;
            if (status === 400) return { fieldTree: field.apiKey, kind: 'server', message: 'Klíč nemá platný tvar.' };
            this.failure.set(failures[status] ?? 'failed');
            return undefined;
          }

          this.saved.emit(source);
          this.source.set(undefined);
          return undefined;
        },
      },
    },
  );

  constructor() {
    // Every opening starts empty; a typed key is not kept after the dialog closes.
    effect(() => {
      this.source();
      untracked(() => {
        this.form().reset({ apiKey: '', apiSecret: '' });
        this.failure.set(undefined);
      });
    });
  }

  protected close(open: boolean): void {
    if (!open && !this.form().submitting()) this.source.set(undefined);
  }
}
