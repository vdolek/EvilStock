import { Component, input } from '@angular/core';
import { Spinner } from '../spinner/spinner';

/**
 * Content that loads again: while busy it stays dimmed and takes no pointer under a progress line and a status saying
 * what goes on. Focus stays where it was.
 */
@Component({
  selector: 'app-busy-overlay',
  imports: [Spinner],
  template: `
    @if (busy()) {
      <span class="line" aria-hidden="true"></span>
    }
    <span class="status" role="status">
      @if (busy()) {
        <app-spinner />{{ text() }}
      }
    </span>
    <div class="content" [attr.aria-busy]="busy()"><ng-content /></div>
  `,
  styleUrl: './busy-overlay.css',
})
export class BusyOverlay {
  readonly busy = input.required<boolean>();
  readonly text = input.required<string>();
}
