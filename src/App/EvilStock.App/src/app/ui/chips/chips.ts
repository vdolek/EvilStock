import { Component, computed, input, model } from '@angular/core';
import { Tooltip } from '../tooltip/tooltip';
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
  /** The icon is a dot in the tone, filled when pressed. */
  dot?: boolean;
}

/**
 * Pill buttons that each check one option; several can be checked at once. The first chip, unless `all` is off, checks
 * all of them by clearing the checks. With `max` checked, the other chips refuse a press and say why.
 */
@Component({
  selector: 'app-chips',
  imports: [Icon, Tooltip],
  template: `
    @if (all()) {
      <button type="button" [attr.aria-pressed]="value().size === 0" (click)="value.set(empty)">
        <app-icon [name]="allIcon()" />
        {{ allLabel() }}
        @if (allCount(); as count) {
          <span class="count numeric">{{ formatCount(count) }}</span>
        }
      </button>
    }
    @for (option of options(); track option.value) {
      <button
        type="button"
        [attr.aria-pressed]="value().has(option.value)"
        [attr.aria-disabled]="full() && !value().has(option.value) ? 'true' : null"
        [class]="(option.tone ?? '') + (option.dot ? ' dot' : '')"
        [appTooltip]="full() && !value().has(option.value) ? (maxText() ?? '') : ''"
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
  /** Whether the first chip checks all. */
  readonly all = input(true);
  /** The most chips checked at once. */
  readonly max = input<number>();
  /** Why a chip cannot be checked once `max` are. */
  readonly maxText = input<string>();
  readonly value = model.required<ReadonlySet<T>>();

  protected readonly full = computed(() => {
    const max = this.max();
    return max !== undefined && this.value().size >= max;
  });

  protected readonly empty: ReadonlySet<T> = new Set();
  protected readonly formatCount = formatCount;

  protected toggle(option: T): void {
    const next = new Set(this.value());
    if (!next.delete(option)) {
      if (this.full()) return;
      next.add(option);
    }
    this.value.set(next);
  }
}
