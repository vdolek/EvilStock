import { Component, input, model, output } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';
import { Tooltip } from '../tooltip/tooltip';
import type { ChartTone } from '../line-chart/line-chart';

export interface SegmentedOption<T extends string> {
  value: T;
  label: string;
  icon?: IconName;
  /** The label where the full one would not fit: on a phone, or in a narrow page with `shortInNarrowPage`. */
  shortLabel?: string;
  /** The chart colour that marks the option with a dot and tints it when chosen. */
  tone?: ChartTone;
}

/** One choice of several side by side; each is a button that is pressed when chosen. */
@Component({
  selector: 'app-segmented',
  imports: [Icon, Tooltip],
  template: `
    @for (option of options(); track option.value) {
      @if (iconOnly() && option.icon) {
        <button
          type="button"
          [attr.aria-pressed]="option.value === value()"
          [disabled]="disabled()"
          [attr.aria-label]="option.label"
          [appTooltip]="option.label"
          (click)="choose(option.value)"
        >
          <app-icon [name]="option.icon" />
        </button>
      } @else {
        <button
          type="button"
          [attr.aria-pressed]="option.value === value()"
          [disabled]="disabled()"
          [class]="option.tone ? 'colored tone-' + option.tone : ''"
          [attr.aria-label]="option.shortLabel ? option.label : null"
          [appTooltip]="option.shortLabel ? option.label : ''"
          [tooltipUnlessShown]="true"
          (click)="choose(option.value)"
        >
          @if (option.tone) {
            <span class="dot" aria-hidden="true"></span>
          }
          @if (option.icon; as icon) {
            <app-icon [name]="icon" />
          }
          @if (option.shortLabel; as shortLabel) {
            <span class="long">{{ option.label }}</span><span class="short">{{ shortLabel }}</span>
          } @else {
            {{ option.label }}
          }
          @if (listOnPhone() && option.value === value()) {
            <app-icon class="check" name="check" />
          }
        </button>
      }
    }
  `,
  styleUrl: './segmented.css',
  host: {
    role: 'group',
    '[attr.aria-label]': 'label()',
    '[class.short-in-narrow-page]': 'shortInNarrowPage()',
    '[class.list-on-phone]': 'listOnPhone()',
  },
})
export class Segmented<T extends string> {
  readonly options = input.required<readonly SegmentedOption<T>[]>();
  readonly label = input.required<string>();
  readonly value = model.required<T>();
  /** Every press of an option, the chosen one included. */
  readonly pressed = output<T>();
  readonly disabled = input(false);
  /** Each option shows its icon alone, its label in a tooltip. */
  readonly iconOnly = input(false);
  /** The short labels stand also where the page is narrower than 60rem. */
  readonly shortInNarrowPage = input(false);
  /** On a phone the options stand in a list, one under another. */
  readonly listOnPhone = input(false);

  protected choose(value: T): void {
    this.value.set(value);
    this.pressed.emit(value);
  }
}
