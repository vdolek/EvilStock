import { Component, computed, inject, input, signal } from '@angular/core';
import { DateRangeInput } from '../ui/date-range-input/date-range-input';
import { formatDay } from '../ui/format';
import { Icon } from '../ui/icon/icon';
import { Segmented, SegmentedOption } from '../ui/segmented/segmented';
import { Sheet } from '../ui/sheet/sheet';
import { Period, firstDay, periodRange } from './period';
import { Selection } from './selection';

/** The period of an investment page, with the field of a custom range; on a phone in a sheet behind a button. */
@Component({
  selector: 'app-period-picker',
  imports: [DateRangeInput, Icon, Segmented, Sheet],
  templateUrl: './period-picker.html',
  styleUrl: './period-controls.css',
  host: { role: 'group', 'aria-label': 'Období' },
})
export class PeriodPicker {
  protected readonly selection = inject(Selection);

  /** The first transaction of the selection, where a custom period after "Od začátku" and its calendar start. */
  readonly start = input<string>();

  protected readonly firstDay = firstDay;
  protected readonly periods: readonly SegmentedOption<Period>[] = [
    { value: 'custom', label: 'Vlastní' },
    { value: 'start', label: 'Od začátku', shortLabel: 'Od zač.' },
    { value: 'year', label: 'Letos' },
    { value: 'months12', label: '12 měsíců', shortLabel: '12 M' },
    { value: 'months3', label: '3 měsíce', shortLabel: '3 M' },
    { value: 'month', label: 'Měsíc', shortLabel: '1 M' },
  ];

  protected readonly sheetOpen = signal(false);
  /** The period on the phone's button; a custom one by its days. */
  protected readonly periodLabel = computed(() => {
    const selection = this.selection;
    const period = selection.period();
    if (period === 'custom') return `${formatDay(selection.customFrom())} – ${formatDay(selection.to())}`;
    return this.periods.find((option) => option.value === period)?.label;
  });

  protected choosePeriod(period: Period): void {
    const selection = this.selection;
    const start = periodRange(selection.period(), selection.to(), selection.customFrom()).from ?? this.start();
    selection.choosePeriod(period, start);
    if (period !== 'custom') {
      this.sheetOpen.set(false);
    }
  }
}
