import { Component, input, model } from '@angular/core';

export interface SegmentedOption<T extends string> {
  value: T;
  label: string;
}

/** One choice of several side by side; each is a button that is pressed when chosen. */
@Component({
  selector: 'app-segmented',
  template: `
    @for (option of options(); track option.value) {
      <button
        type="button"
        [attr.aria-pressed]="option.value === value()"
        [disabled]="disabled()"
        (click)="value.set(option.value)"
      >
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
