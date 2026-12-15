import { Component, DOCUMENT, inject, input, linkedSignal } from '@angular/core';
import { Button } from '../../ui/button/button';
import { DateInput } from '../../ui/date-input/date-input';
import { Icon } from '../../ui/icon/icon';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Period, firstDay, periodRange } from './period';
import { Selection } from './selection';

/** The overview's period and day, with the copy of the address. */
@Component({
  selector: 'app-overview-period',
  imports: [Button, DateInput, Icon, Segmented],
  templateUrl: './overview-period.html',
  styleUrl: './overview-period.css',
  host: { role: 'group', 'aria-label': 'Období' },
})
export class OverviewPeriod {
  private readonly document = inject(DOCUMENT);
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

  /** The outcome of copying the address, until the selection changes. */
  protected readonly copied = linkedSignal<unknown, 'copied' | 'failed' | undefined>({
    source: this.selection.params,
    computation: () => undefined,
  });

  protected choosePeriod(period: Period): void {
    const selection = this.selection;
    const start = periodRange(selection.period(), selection.to(), selection.customFrom()).from ?? this.start();
    selection.choosePeriod(period, start);
  }

  protected async copyLink(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.document.location.href);
      this.copied.set('copied');
    } catch {
      this.copied.set('failed');
    }
  }
}
