import { Component, effect, input, signal } from '@angular/core';
import { Button } from '../button/button';

/** Shows or hides the password of the given input; it sits in an input frame's `[inputEnd]` slot. */
@Component({
  selector: 'app-password-toggle',
  imports: [Button],
  template: `<button
    appButton
    class="in-field"
    type="button"
    variant="ghost"
    aria-label="Zobrazit heslo"
    [icon]="shown() ? 'eye-off' : 'eye'"
    [small]="true"
    [iconOnly]="true"
    [attr.aria-pressed]="shown()"
    [attr.aria-controls]="input().id"
    (click)="shown.set(!shown())"
  ></button>`,
  styleUrl: './password-toggle.css',
})
export class PasswordToggle {
  readonly input = input.required<HTMLInputElement>();

  protected readonly shown = signal(false);

  constructor() {
    effect(() => {
      this.input().type = this.shown() ? 'text' : 'password';
    });
  }
}
