import { Component, input, model } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

export interface SegmentedOption<T extends string> {
  value: T;
  label: string;
  icon?: IconName;
}

/** One choice of several side by side; each is a button that is pressed when chosen. */
@Component({
  selector: 'app-segmented',
  imports: [Icon],
  template: `
    @for (option of options(); track option.value) {
      <button
        type="button"
        [attr.aria-pressed]="option.value === value()"
        [disabled]="disabled()"
        (click)="value.set(option.value)"
      >
        @if (option.icon; as icon) {
          <app-icon [name]="icon" />
        }
        {{ option.label }}
      </button>
    }
  `,
  styleUrl: './segmented.css',
  host: { role: 'group', '[attr.aria-label]': 'label()' },
})
export class Segmented<T extends string> {
  readonly options = input.required<readonly SegmentedOption<T>[]>();
  readonly label = input.required<string>();
  readonly value = model.required<T>();
  readonly disabled = input(false);
}
