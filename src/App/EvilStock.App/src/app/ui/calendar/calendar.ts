import 'cally';
import { NgTemplateOutlet } from '@angular/common';
import { CUSTOM_ELEMENTS_SCHEMA, Component, computed, input, linkedSignal, output, signal } from '@angular/core';
import { Button } from '../button/button';
import { formatCount, formatDay, plural } from '../format';
import { Icon } from '../icon/icon';
import { monthRange } from '../month-calendar/months';
import { DayRange, addMonths, clampDay, monthOf, pageAfterFocus, pragueDay, realDay } from './day';

const monthName = new Intl.DateTimeFormat('cs-CZ', { month: 'long', timeZone: 'UTC' });

/** The day of a cally event, in the API's form. */
function eventDay(event: Event): string | undefined {
  return event instanceof CustomEvent && event.detail instanceof Date
    ? event.detail.toISOString().slice(0, 10)
    : undefined;
}

/** The parts of a day that starts or ends its month, which cally names by a day in UTC. */
function monthEdges(day: Date): string {
  if (day.getUTCDate() === 1) return 'month-start';
  const next = new Date(day);
  next.setUTCDate(next.getUTCDate() + 1);
  return next.getUTCDate() === 1 ? 'month-end' : '';
}

/**
 * A month of days from Monday, with today marked, that chooses a day between `min` and `max`; days go in and out in
 * the API's form, `2026-12-08`. The arrows move by a month and by a year; the keyboard moves as cally's grid does. In
 * the `range` mode it shows `months` months, the last one holding the end of the range, and chooses a range by two
 * clicks, or a whole month by its heading.
 */
@Component({
  selector: 'app-calendar',
  imports: [Button, Icon, NgTemplateOutlet],
  templateUrl: './calendar.html',
  styleUrls: ['./calendar.css', './calendar-range.css'],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  host: { '[class.range]': "mode() === 'range'", '[class.single]': 'months() === 1' },
})
export class Calendar {
  readonly mode = input<'day' | 'range'>('day');
  readonly value = input('');
  /** The range of the `range` mode. */
  readonly from = input('');
  readonly to = input('');
  readonly months = input<1 | 2>(2);
  /** Whether the heading of a month chooses the month in the `range` mode. */
  readonly headings = input(true);
  readonly min = input<string>();
  readonly max = input<string>();
  readonly valueChange = output<string>();
  readonly rangeChange = output<DayRange>();
  /** The first day of a range, clicked while the last one is awaited. */
  readonly rangeStart = output<string>();

  protected readonly today = pragueDay(new Date());
  // A value or a limit that is no real day, such as one from the address, counts as unset.
  protected readonly day = computed(() => realDay(this.value()) ?? '');
  protected readonly minDay = computed(() => realDay(this.min()));
  protected readonly maxDay = computed(() => realDay(this.max()));
  /** The day the keyboard is on; its month is the one shown. */
  protected readonly focused = linkedSignal(() => clampDay(this.day() || this.today, this.minDay(), this.maxDay()));
  protected readonly month = computed(() => this.monthText(this.focused()));
  protected readonly todayAllowed = computed(() => clampDay(this.today, this.minDay(), this.maxDay()) === this.today);
  protected readonly formatDay = formatDay;
  protected readonly monthEdges = monthEdges;

  /** The range shown: the inputs' until two clicks choose another. */
  protected readonly chosen = linkedSignal<DayRange | undefined>(() => {
    const from = realDay(this.from());
    const to = realDay(this.to());
    return from && to && from <= to ? { from, to } : undefined;
  });
  protected readonly rangeValue = computed(() => {
    const chosen = this.chosen();
    return chosen ? `${chosen.from}/${chosen.to}` : '';
  });
  /** The first day clicked, while the last one is awaited. */
  protected readonly start = signal<string | undefined>(undefined);
  /**
   * The first month cally is drawn from, so that the last one holds the end of the range; each arrow draws cally anew,
   * as a new object even for the same month, which the keyboard may have paged away from.
   */
  protected readonly drawn = linkedSignal(() => ({
    page: this.clampPage(monthOf(addMonths(realDay(this.to()) ?? this.today, 1 - this.months()))),
  }));
  /** The first month shown, which the keyboard moves inside cally. */
  protected readonly page = linkedSignal(() => this.drawn().page);
  /** The day the keyboard is on in the range mode: a day of the range in the first month, or its first day. */
  protected readonly rangeFocused = linkedSignal(() => {
    const page = this.drawn().page;
    const inPage = [realDay(this.from()), realDay(this.to())].find((day) => day && monthOf(day) === page);
    return clampDay(inPage ?? page, this.minDay(), this.maxDay());
  });
  protected readonly firstMonth = computed(() => this.monthHeading(this.page()));
  protected readonly secondMonth = computed(() => this.monthHeading(addMonths(this.page(), 1)));
  protected readonly rangeText = computed(() => {
    const chosen = this.chosen();
    if (!chosen) return undefined;
    const days = daysBetween(chosen.from, chosen.to) + 1;
    return {
      from: formatDay(chosen.from),
      to: formatDay(chosen.to),
      days: `${formatCount(days)} ${plural(days, 'den', 'dny', 'dní')}`,
    };
  });

  /** Whether moving by `months` reaches another month inside the limits. */
  protected canMove(months: number): boolean {
    if (this.mode() === 'range') return this.clampPage(addMonths(this.page(), months)) !== this.page();
    return this.moved(months).slice(0, 7) !== this.focused().slice(0, 7);
  }

  protected move(months: number): void {
    if (this.mode() === 'range') {
      this.drawn.set({ page: this.clampPage(addMonths(this.page(), months)) });
      return;
    }
    this.focused.set(this.moved(months));
  }

  protected focusDay(event: Event): void {
    const day = eventDay(event);
    if (!day) return;
    if (this.mode() === 'range') {
      this.rangeFocused.set(day);
      this.page.set(pageAfterFocus(this.page(), day, this.months()));
      return;
    }
    this.focused.set(day);
  }

  protected choose(event: Event): void {
    const target = event.target;
    if (!(target instanceof HTMLElement && 'value' in target && typeof target.value === 'string' && target.value))
      return;
    if (this.mode() === 'day') {
      this.valueChange.emit(target.value);
      return;
    }
    const [from = '', to = ''] = target.value.split('/');
    this.start.set(undefined);
    this.chosen.set({ from, to });
    this.rangeChange.emit({ from, to });
  }

  /** The whole month, inside the limits, in place of two clicks. */
  protected chooseMonth(month: string): void {
    const range = monthRange(month, month, this.minDay(), this.maxDay());
    this.start.set(undefined);
    this.chosen.set(range);
    this.rangeChange.emit(range);
  }

  protected startRange(event: Event): void {
    const day = eventDay(event);
    this.start.set(day);
    if (day) this.rangeStart.emit(day);
  }

  private moved(months: number): string {
    return clampDay(addMonths(this.focused(), months), this.minDay(), this.maxDay());
  }

  /** `page` moved so that all its months lie inside the limits, the first one before all. */
  private clampPage(page: string): string {
    const max = this.maxDay();
    const min = this.minDay();
    const last = max ? addMonths(monthOf(max), 1 - this.months()) : undefined;
    return clampDay(page, min && monthOf(min), last);
  }

  /** The heading of a month of the range mode, which chooses it when a day of it lies inside the limits. */
  private monthHeading(month: string): { day: string; name: string; year: string; allowed: boolean } {
    const min = this.minDay();
    const max = this.maxDay();
    const allowed = (!min || month >= monthOf(min)) && (!max || month <= max);
    return { day: month, ...this.monthText(month), allowed };
  }

  private monthText(day: string): { name: string; year: string } {
    return { name: monthName.format(new Date(`${day}T00:00:00Z`)), year: day.slice(0, 4) };
  }
}

/** The whole days from `from` to `to`. */
function daysBetween(from: string, to: string): number {
  return Math.round((Date.parse(to) - Date.parse(from)) / 86_400_000);
}
