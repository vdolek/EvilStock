import { Component, computed, inject, input, signal } from '@angular/core';
import { firstDay } from '../../investments/period';
import { DateRangeInput } from '../../ui/date-range-input/date-range-input';
import { formatDay } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Sheet } from '../../ui/sheet/sheet';
import { Horizon } from './horizon';
import { ProjectionState } from './projection-state';

const horizonOptions: readonly SegmentedOption<Horizon>[] = [
  { value: '5', label: '+5 let' },
  { value: '10', label: '+10 let' },
  { value: '20', label: '+20 let' },
  { value: 'custom', label: 'Vlastní' },
];

/**
 * The period of the projection, with its range from the start; on a phone in a sheet behind a button. The range spans
 * today, which a single year or month seldom does, so the headings of its calendar choose nothing.
 */
@Component({
  selector: 'app-horizon-picker',
  imports: [DateRangeInput, Icon, Segmented, Sheet],
  template: `
    <button
      type="button"
      class="period-button"
      aria-haspopup="dialog"
      [attr.aria-label]="'Období projekce: ' + label()"
      (click)="sheetOpen.set(true)"
    >
      <app-icon name="calendar" />
      <span class="period-label">{{ label() }}</span>
      <app-icon name="chevron-down" />
    </button>

    <app-sheet heading="Období projekce" icon="calendar" [(open)]="sheetOpen">
      <div class="controls">
        <div class="range">
          <app-date-range-input
            label="Období projekce"
            [from]="start() ?? ''"
            [to]="state.range().to"
            [headings]="false"
            [min]="first() ?? firstDay"
            [max]="state.latest()"
            [error]="state.rangeError()"
            (rangeChange)="state.chooseRange($event)"
          />
        </div>
        <span class="from-start">Od začátku</span>
        <app-segmented
          class="periods"
          label="Předvolba období"
          [options]="horizonOptions"
          [value]="state.horizon()"
          (valueChange)="choose($event)"
        />
      </div>
    </app-sheet>
  `,
  styleUrls: ['../../investments/period-controls.css', './horizon-picker.css'],
  host: { role: 'group', 'aria-label': 'Období projekce' },
})
export class HorizonPicker {
  protected readonly state = inject(ProjectionState);

  /** The start of the projection's history. */
  readonly start = input<string>();
  /** The first month of the selection's history, where the calendar starts. */
  readonly first = input<string>();

  protected readonly firstDay = firstDay;
  protected readonly horizonOptions = horizonOptions;
  protected readonly sheetOpen = signal(false);

  /** The horizon on the phone's button; a custom one by its end. */
  protected readonly label = computed(() => {
    const horizon = this.state.horizon();
    if (horizon === 'custom') return `do ${formatDay(this.state.range().to)}`;
    return horizonOptions.find((option) => option.value === horizon)?.label;
  });

  protected choose(horizon: Horizon): void {
    this.state.chooseHorizon(horizon);
    if (horizon !== 'custom') this.sheetOpen.set(false);
  }
}
