import { Component, input, model } from '@angular/core';
import { formatCount } from '../format';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

export interface ChipOption<T extends string> {
  value: T;
  label: string;
  icon: IconName;
  count?: number;
  /** A class that sets `--tone-color`, which tints the chip when pressed. */
  tone?: string;
}

/**
 * Pill buttons that each check one option; several can be checked at once. The first chip checks all of them by
 * clearing the checks.
 */
@Component({
  selector: 'app-chips',
  imports: [Icon],
  template: `
    <button type="button" [attr.aria-pressed]="value().size === 0" (click)="value.set(empty)">
      <app-icon [name]="allIcon()" />
      {{ allLabel() }}
      @if (allCount(); as count) {
        <span class="count numeric">{{ formatCount(count) }}</span>
      }
    </button>
    @for (option of options(); track option.value) {
      <button
        type="button"
        [attr.aria-pressed]="value().has(option.value)"
        [class]="option.tone ?? ''"
        (click)="toggle(option.value)"
      >
        <app-icon [name]="option.icon" />
        {{ option.label }}
        @if (option.count !== undefined) {
          <span class="count numeric">{{ formatCount(option.count) }}</span>
        }
      </button>
    }
  `,
  styleUrl: './chips.css',
  host: { role: 'group', '[attr.aria-label]': 'label()' },
})
export class Chips<T extends string> {
  readonly options = input.required<readonly ChipOption<T>[]>();
  readonly label = input.required<string>();
  readonly allLabel = input('Vše');
  readonly allIcon = input<IconName>('list-details');
  readonly allCount = input<number>();
  readonly value = model.required<ReadonlySet<T>>();

  protected readonly empty: ReadonlySet<T> = new Set();
  protected readonly formatCount = formatCount;

  protected toggle(option: T): void {
    const next = new Set(this.value());
    if (!next.delete(option)) next.add(option);
    this.value.set(next);
  }
}
