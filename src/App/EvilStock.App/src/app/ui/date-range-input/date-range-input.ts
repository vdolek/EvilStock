import { Component, ElementRef, inject, input, linkedSignal, output, signal } from '@angular/core';
import { Button } from '../button/button';
import { Calendar } from '../calendar/calendar';
import { DayRange } from '../calendar/day';
import { CalendarLayer } from '../calendar-layer/calendar-layer';
import { MonthCalendar } from '../month-calendar/month-calendar';
import { wholeMonths } from '../month-calendar/months';
import { Segmented, SegmentedOption } from '../segmented/segmented';
import { parseDay } from '../date-input/date-input';
import { formatDay } from '../format';
import { Icon } from '../icon/icon';

let nextId = 0;

/** Text that is not a day stays as typed. */
function dayText(value: () => string) {
  return linkedSignal<string, string>({
    source: value,
    computation: (day, previous) => (day ? formatDay(day) : (previous?.value ?? '')),
  });
}

type Unit = 'months' | 'days';

const units: readonly SegmentedOption<Unit>[] = [
  { value: 'months', label: 'Měsíce', icon: 'calendar-month' },
  { value: 'days', label: 'Dny', icon: 'calendar-event' },
];

/**
 * One field with the days Od and Do, written and shown as `9. 12. 2026`, whose button opens a calendar for a range
 * between `min` and `max`: `app-month-calendar`, or `app-calendar` when the range is not whole months or the user
 * switches to days. On a desktop a click into an input opens it too and leaves the focus there, and typing closes it.
 * On a desktop the second click in the calendar applies the range; on a phone the calendar rises from the bottom edge
 * and applies it on Použít. A typed day that is not one emits an empty string. `error` shows in a bubble under the
 * field.
 */
@Component({
  selector: 'app-date-range-input',
  imports: [Button, Calendar, CalendarLayer, Icon, MonthCalendar, Segmented],
  templateUrl: './date-range-input.html',
  styleUrl: './date-range-input.css',
  host: {
    role: 'group',
    '[attr.aria-label]': 'label()',
    '[class.open]': 'open()',
    '[class.invalid]': '!!error()',
    '(window:resize)': 'readMonths()',
  },
})
export class DateRangeInput {
  /** The name of the range, which heads the calendar on a phone. */
  readonly label = input.required<string>();
  readonly from = input.required<string>();
  readonly to = input.required<string>();
  /** Whether the headings of the calendar choose a whole year or month. */
  readonly headings = input(true);
  readonly min = input<string>();
  readonly max = input<string>();
  readonly error = input<string>();
  readonly rangeChange = output<DayRange>();

  private readonly ownId = `date-range-input-${String(nextId++)}`;
  protected readonly errorId = `${this.ownId}-error`;
  protected readonly panelId = `${this.ownId}-calendar`;
  protected readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly fromText = dayText(this.from);
  protected readonly toText = dayText(this.to);
  protected readonly open = signal(false);
  /** The months of the calendar as the stylesheet sets them: one on a phone, which applies a range on Použít. */
  protected readonly months = signal<1 | 2>(2);
  /** The range chosen on a phone, until Použít applies it; a new first click drops it. */
  protected readonly draft = signal<DayRange | undefined>(undefined);
  protected readonly units = units;
  protected readonly unit = signal<Unit>('months');

  protected typedFrom(text: string): void {
    const day = parseDay(text);
    this.fromText.set(day ? formatDay(day) : text);
    this.rangeChange.emit({ from: day ?? '', to: this.to() });
  }

  protected typedTo(text: string): void {
    const day = parseDay(text);
    this.toText.set(day ? formatDay(day) : text);
    this.rangeChange.emit({ from: this.from(), to: day ?? '' });
  }

  protected toggle(layer: CalendarLayer): void {
    this.prepare();
    layer.toggle();
  }

  protected openFromInput(layer: CalendarLayer): void {
    if (this.open()) return;
    this.prepare();
    layer.openFromInput();
  }

  private prepare(): void {
    this.draft.set(undefined);
    const range = { from: this.from(), to: this.to() };
    this.unit.set(!range.from || !range.to || wholeMonths(range, this.min(), this.max()) ? 'months' : 'days');
    this.readMonths();
  }

  protected switchUnit(unit: Unit): void {
    this.unit.set(unit);
    this.draft.set(undefined);
  }

  protected readMonths(): void {
    this.months.set(getComputedStyle(this.host).getPropertyValue('--date-range-months').trim() === '1' ? 1 : 2);
  }

  /** A range clicked applies at once unless the calendar has its own Použít, as on a phone. */
  protected chosen(range: DayRange): void {
    if (this.months() === 1) {
      this.draft.set(range);
      return;
    }
    this.apply(range);
  }

  protected apply(range: DayRange | undefined): void {
    this.open.set(false);
    if (range) this.rangeChange.emit(range);
  }
}
