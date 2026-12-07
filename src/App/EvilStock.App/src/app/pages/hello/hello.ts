import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { GreetingsService, listGreetingsResource } from '../../api/generated';
import type { GreetingCreate } from '../../api/generated/model';

const textMaxLength = 200;

@Component({
  selector: 'app-hello',
  imports: [DatePipe, FormField, FormRoot],
  templateUrl: './hello.html',
  styleUrl: './hello.css',
})
export class Hello {
  private readonly greetingsService = inject(GreetingsService);

  protected readonly greetings = listGreetingsResource();
  protected readonly saveFailed = signal(false);

  private readonly model = signal<GreetingCreate>({ text: '' });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.text, { message: 'Zadejte text pozdravu.' });
      validate(path.text, ({ value }) =>
        value() !== '' && value().trim() === ''
          ? { kind: 'blank', message: 'Pozdrav nesmí obsahovat jen mezery.' }
          : undefined,
      );
      maxLength(path.text, textMaxLength, {
        message: `Pozdrav může mít nejvýše ${String(textMaxLength)} znaků.`,
      });
    },
    {
      submission: {
        action: async (field) => {
          this.saveFailed.set(false);

          try {
            await firstValueFrom(this.greetingsService.createGreeting(field().value()));
          } catch (error) {
            if (error instanceof HttpErrorResponse && error.status === 400)
              return { fieldTree: field.text, kind: 'server', message: 'Server pozdrav odmítl jako neplatný.' };

            this.saveFailed.set(true);
            return undefined;
          }

          field().reset({ text: '' });
          this.greetings.reload();
          return undefined;
        },
      },
    },
  );
}
