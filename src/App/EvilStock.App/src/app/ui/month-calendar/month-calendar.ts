import { Component, computed, input, linkedSignal, output, signal } from '@angular/core';
import { Button } from '../button/button';
import { DayRange, monthOf, monthsBetween, pragueDay, realDay } from '../calendar/day';
import { formatCount, plural } from '../format';
import { Icon } from '../icon/icon';
import { monthRange } from './months';

const shortName = new Intl.DateTimeFormat('cs-CZ', { month: 'short', timeZone: 'UTC' });
const longName = new Intl.DateTimeFormat('cs-CZ', { month: 'long', year: 'numeric', timeZone: 'UTC' });

interface MonthCell {
  readonly day: string;
  readonly short: string;
  readonly name: string;
  readonly disabled: boolean;
  readonly edge: boolean;
  readonly inside: boolean;
  readonly from: boolean;
  readonly to: boolean;
  readonly current: boolean;
}

/**
 * The months of `years` years in rows of quarters, which choose a range of whole months between `min` and `max` by
 * two clicks, or a whole year by its heading; the range ends on the last day of its last month and starts on the
 * first day of its first one, both inside the limits. Days go in and out in the API's form, `2026-12-08`. The arrows
 * move by a year.
 */
@Component({
  selector: 'app-month-calendar',
  imports: [Button, Icon],
  templateUrl: './month-calendar.html',
  styleUrl: './month-calendar.css',
})
export class MonthCalendar {
  readonly from = input('');
  readonly to = input('');
  readonly years = input<1 | 2>(2);
  /** Whether the heading of a year chooses the year. */
  readonly headings = input(true);
  readonly min = input<string>();
  readonly max = input<string>();
  readonly rangeChange = output<DayRange>();
  /** The first month of a range, clicked while the last one is awaited. */
  readonly rangeStart = output<string>();

  private readonly today = pragueDay(new Date());
  private readonly minDay = computed(() => realDay(this.min()));
  private readonly maxDay = computed(() => realDay(this.max()));
  private readonly firstYear = computed(() => Number((this.minDay() ?? '0000').slice(0, 4)));
  private readonly lastYearAllowed = computed(() => Number((this.maxDay() ?? this.today).slice(0, 4)));

  /** The last year shown, which holds the end of the range. */
  protected readonly lastYear = linkedSignal(() =>
    this.clampYear(Number((realDay(this.to()) ?? this.maxDay() ?? this.today).slice(0, 4))),
  );
  /** The months shown: the inputs' until two clicks choose others. */
  protected readonly chosen = linkedSignal<{ first: string; last: string } | undefined>(() => {
    const from = realDay(this.from());
    const to = realDay(this.to());
    return from && to && from <= to ? { first: monthOf(from), last: monthOf(to) } : undefined;
  });
  /** The first month clicked, while the last one is awaited. */
  protected readonly start = signal<string | undefined>(undefined);
  protected readonly hovered = signal<string | undefined>(undefined);

  protected readonly shown = computed(() => {
    const last = this.lastYear();
    const years = Array.from({ length: this.years() }, (_, index) => last - this.years() + 1 + index);
    return years.map((year) => {
      const months = this.monthsOf(year);
      return { year, months, allowed: months.some((month) => !month.disabled) };
    });
  });

  protected readonly text = computed(() => {
    const start = this.start();
    if (start) return `Začátek ${monthText(start)}, vyberte konec`;
    const chosen = this.chosen();
    if (!chosen) return undefined;
    const count = monthsBetween(chosen.first, chosen.last) + 1;
    const months = `${formatCount(count)} ${plural(count, 'měsíc', 'měsíce', 'měsíců')}`;
    return chosen.first === chosen.last
      ? `${monthText(chosen.first)} · ${months}`
      : `${monthText(chosen.first)} – ${monthText(chosen.last)} · ${months}`;
  });

  protected canMove(years: number): boolean {
    return this.clampYear(this.lastYear() + years) !== this.lastYear();
  }

  protected move(years: number): void {
    this.lastYear.set(this.clampYear(this.lastYear() + years));
  }

  protected choose(month: string): void {
    const start = this.start();
    if (!start) {
      this.start.set(month);
      this.rangeStart.emit(month);
      return;
    }
    this.start.set(undefined);
    const [first, last] = start <= month ? [start, month] : [month, start];
    this.chosen.set({ first, last });
    this.rangeChange.emit(monthRange(first, last, this.minDay(), this.maxDay()));
  }

  /** The whole year, inside the limits, in place of two clicks. */
  protected chooseYear(year: number): void {
    const first = `${String(year)}-01-01`;
    const last = `${String(year)}-12-01`;
    const range = monthRange(first, last, this.minDay(), this.maxDay() ?? this.today);
    this.start.set(undefined);
    this.chosen.set({ first: monthOf(range.from), last: monthOf(range.to) });
    this.rangeChange.emit(range);
  }

  private monthsOf(year: number): MonthCell[] {
    const start = this.start();
    const hovered = this.hovered();
    const chosen = this.chosen();
    const [first, last] = start
      ? [start, hovered ?? start].sort()
      : chosen
        ? [chosen.first, chosen.last]
        : [undefined, undefined];
    const min = this.minDay();
    const max = this.maxDay() ?? this.today;
    const current = monthOf(this.today);
    return Array.from({ length: 12 }, (_, index) => {
      const day = `${String(year)}-${String(index + 1).padStart(2, '0')}-01`;
      const moment = new Date(`${day}T00:00:00Z`);
      const edge = day === start || (!start && (day === first || day === last));
      const span = first !== undefined && last !== undefined && first !== last;
      return {
        day,
        short: shortName.format(moment),
        name: longName.format(moment),
        disabled: (min !== undefined && day < monthOf(min)) || day > monthOf(max),
        edge,
        inside: span && first < day && day < last,
        from: span && day === first,
        to: span && day === last,
        current: day === current,
      };
    });
  }

  private clampYear(year: number): number {
    return Math.min(Math.max(year, this.firstYear() + this.years() - 1), this.lastYearAllowed());
  }
}

function monthText(month: string): string {
  return `${shortName.format(new Date(`${month}T00:00:00Z`))} ${month.slice(0, 4)}`;
}
