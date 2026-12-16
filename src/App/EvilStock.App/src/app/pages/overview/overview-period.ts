import { Component, inject, input } from '@angular/core';
import { CopyLink } from './copy-link';
import { DateRangeInput } from '../../ui/date-range-input/date-range-input';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Period, firstDay, periodRange } from './period';
import { Selection } from './selection';

/** The overview's period, with the field of a custom range and, on a desktop, the copy of the address. */
@Component({
  selector: 'app-overview-period',
  imports: [CopyLink, DateRangeInput, Segmented],
  templateUrl: './overview-period.html',
  styleUrl: './overview-period.css',
  host: { role: 'group', 'aria-label': 'Období' },
})
export class OverviewPeriod {
  protected readonly selection = inject(Selection);

  /** The first day of the data shown, where a custom period after "Od začátku" starts. */
  readonly start = input<string>();

  protected readonly firstDay = firstDay;
  protected readonly periods: readonly SegmentedOption<Period>[] = [
    { value: 'start', label: 'Od začátku' },
    { value: 'year', label: 'Letos' },
    { value: 'months12', label: '12 měsíců' },
    { value: 'months3', label: '3 měsíce' },
    { value: 'month', label: 'Měsíc' },
    { value: 'custom', label: 'Vlastní' },
  ];

  protected choosePeriod(period: Period): void {
    const selection = this.selection;
    const start = periodRange(selection.period(), selection.to(), selection.customFrom()).from ?? this.start();
    selection.choosePeriod(period, start);
  }
}
