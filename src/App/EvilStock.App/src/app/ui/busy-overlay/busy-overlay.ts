import { Component, input } from '@angular/core';
import { Spinner } from '../spinner/spinner';

/**
 * Content that loads again: while busy it stays dimmed and inert under a progress line and a status saying what goes
 * on.
 */
@Component({
  selector: 'app-busy-overlay',
  imports: [Spinner],
  template: `
    @if (busy()) {
      <span class="line" aria-hidden="true"></span>
      <app-spinner class="status" [text]="text()" />
    }
    <div class="content" [attr.aria-busy]="busy()" [inert]="busy()"><ng-content /></div>
  `,
  styleUrl: './busy-overlay.css',
})
export class BusyOverlay {
  readonly busy = input.required<boolean>();
  readonly text = input.required<string>();
}
