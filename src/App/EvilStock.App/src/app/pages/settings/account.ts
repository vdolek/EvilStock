import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { form, FormField, FormRoot, maxLength, minLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../api/generated';
import { Session } from '../../auth/session';
import { SignOut } from '../../auth/sign-out';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Field } from '../../ui/field/field';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Columns } from '../../ui/columns/columns';
import { PrivateMode } from '../../ui/private/private-mode';
import { Switch } from '../../ui/switch/switch';
import { PageHeader } from '../../ui/page-header/page-header';
import { PasswordToggle } from '../../ui/password-toggle/password-toggle';
import { settingsCrumbs } from './crumbs';

const passwordMinLength = 12;
const passwordMaxLength = 128;

interface PasswordForm {
  currentPassword: string;
  newPassword: string;
  repeatedPassword: string;
}

const empty: PasswordForm = { currentPassword: '', newPassword: '', repeatedPassword: '' };

type Outcome = 'changed' | 'locked' | 'failed';

@Component({
  selector: 'app-account',
  imports: [Alert, Button, Card, Columns, Field, FormField, FormRoot, InputFrame, PageHeader, PasswordToggle, Switch],
  templateUrl: './account.html',
  styleUrls: ['../page.css', './account.css'],
})
export class Account {
  private readonly auth = inject(AuthService);
  private readonly session = inject(Session);
  protected readonly signOut = inject(SignOut);
  protected readonly privateMode = inject(PrivateMode);
  protected readonly crumbs = settingsCrumbs;

  protected readonly email = computed(() => this.session.user()?.email ?? '');

  protected readonly outcome = signal<Outcome | undefined>(undefined);

  private readonly model = signal<PasswordForm>({ ...empty });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.currentPassword, { message: 'Zadejte současné heslo.' });
      required(path.newPassword, { message: 'Zadejte nové heslo.' });
      minLength(path.newPassword, passwordMinLength, {
        message: `Nové heslo musí mít aspoň ${String(passwordMinLength)} znaků.`,
      });
      maxLength(path.newPassword, passwordMaxLength, {
        message: `Nové heslo může mít nejvýše ${String(passwordMaxLength)} znaků.`,
      });
      required(path.repeatedPassword, { message: 'Zadejte nové heslo znovu.' });
      validate(path.repeatedPassword, ({ value, valueOf }) =>
        value() !== '' && value() !== valueOf(path.newPassword)
          ? { kind: 'mismatch', message: 'Hesla se neshodují.' }
          : undefined,
      );
    },
    {
      submission: {
        action: async (field) => {
          this.outcome.set(undefined);
          const { currentPassword, newPassword } = field().value();

          try {
            await firstValueFrom(this.auth.changePassword({ currentPassword, newPassword }));
          } catch (error) {
            if (error instanceof HttpErrorResponse && error.status === 400 && rejects(error, 'CurrentPassword'))
              return { fieldTree: field.currentPassword, kind: 'server', message: 'Současné heslo nesouhlasí.' };
            if (error instanceof HttpErrorResponse && error.status === 400 && rejects(error, 'NewPassword'))
              return { fieldTree: field.newPassword, kind: 'server', message: 'Server nové heslo odmítl.' };

            this.outcome.set(error instanceof HttpErrorResponse && error.status === 423 ? 'locked' : 'failed');
            return undefined;
          }

          field().reset({ ...empty });
          this.outcome.set('changed');
          return undefined;
        },
      },
    },
  );

  protected readonly minLength = passwordMinLength;
}

/** Whether a validation problem names the field, whatever the case of its key. */
function rejects(error: HttpErrorResponse, field: string): boolean {
  const errors: unknown = (error.error as { errors?: unknown } | null)?.errors;
  return (
    typeof errors === 'object' &&
    errors !== null &&
    Object.keys(errors).some((key) => key.toLowerCase() === field.toLowerCase())
  );
}
