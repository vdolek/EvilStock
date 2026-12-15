import { Component, input } from '@angular/core';
import { Spinner } from '../spinner/spinner';

/**
 * Content that loads again: while busy it stays dimmed and takes no pointer, with `text` under a progress line and a
 * status saying what goes on. Without `text` it only dims, for content that loads with another overlay's. Focus stays
 * where it was.
 */
@Component({
  selector: 'app-busy-overlay',
  imports: [Spinner],
  template: `
    @if (text(); as text) {
      @if (busy()) {
        <span class="line" aria-hidden="true"></span>
      }
      <span class="status" role="status">
        @if (busy()) {
          <app-spinner />{{ text }}
        }
      </span>
    }
    <div class="content" [attr.aria-busy]="busy()"><ng-content /></div>
  `,
  styleUrl: './busy-overlay.css',
  host: { '[class.flush]': 'flush()', '[class.fill]': 'fill()' },
})
export class BusyOverlay {
  readonly busy = input.required<boolean>();
  readonly text = input<string>();
  /** The content is a table reaching the edges of a flush card: the line lies on its top edge, the status below its header row. */
  readonly flush = input(false);
  /** The content stretches to the height the host is given. */
  readonly fill = input(false);
}
