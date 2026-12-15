import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

/**
 * The loading icon; with a text it is a status saying what goes on. `block` centres it in the space of content that
 * is loading for the first time.
 */
@Component({
  selector: 'app-spinner',
  imports: [Icon],
  template: `<app-icon class="spin" name="loader-2" />{{ text() }}`,
  styleUrl: './spinner.css',
  host: {
    '[attr.role]': "text() ? 'status' : null",
    '[class.block]': 'block()',
  },
})
export class Spinner {
  readonly text = input<string>();
  readonly block = input(false);
}
