import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { form, FormField, FormRoot, required } from '@angular/forms/signals';
import { Router } from '@angular/router';
import type { LoginRequest } from '../../api/generated/model';
import { returnTarget } from '../../auth/return-url';
import { Session } from '../../auth/session';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Field } from '../../ui/field/field';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { PasswordToggle } from '../../ui/password-toggle/password-toggle';

type Failure = 'credentials' | 'locked' | 'throttled' | 'other';

@Component({
  selector: 'app-login',
  imports: [Alert, Button, Field, FormField, FormRoot, Icon, InputFrame, PasswordToggle],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly session = inject(Session);
  private readonly router = inject(Router);

  /** The page to return to, from the `return` query. */
  readonly return = input<string>();

  protected readonly failure = signal<Failure | undefined>(undefined);

  private readonly model = signal<LoginRequest>({ email: '', password: '' });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.email, { message: 'Zadejte e-mail.' });
      required(path.password, { message: 'Zadejte heslo.' });
    },
    {
      submission: {
        action: async (field) => {
          this.failure.set(undefined);

          try {
            await this.session.signIn(field().value());
          } catch (error) {
            this.failure.set(describe(error));
            return undefined;
          }

          await this.router.navigateByUrl(returnTarget(this.return()));
          return undefined;
        },
      },
    },
  );
}

function describe(error: unknown): Failure {
  if (!(error instanceof HttpErrorResponse)) return 'other';

  switch (error.status) {
    case 401:
      return 'credentials';
    case 423:
      return 'locked';
    case 429:
      return 'throttled';
    default:
      return 'other';
  }
}
