import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

/**
 * A label above its control and, below it, the hint, which an error replaces. The control is projected and
 * carries the `id` given as `for` and points `aria-describedby` at `<for>-message`.
 */
@Component({
  selector: 'app-field',
  imports: [Icon],
  template: `
    <label [for]="for()">
      {{ label() }}
      @if (required()) {
        <span class="required" aria-hidden="true">*</span>
      }
    </label>
    <ng-content />
    @if (error(); as error) {
      <p class="error" [id]="for() + '-message'"><app-icon name="alert-circle" />{{ error }}</p>
    } @else if (hint(); as hint) {
      <p class="hint" [id]="for() + '-message'">{{ hint }}</p>
    }
  `,
  styleUrl: './field.css',
})
export class Field {
  readonly for = input.required<string>();
  readonly label = input.required<string>();
  readonly hint = input<string>();
  readonly error = input<string>();
  readonly required = input(false);
}
