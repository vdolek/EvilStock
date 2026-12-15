import 'cally';
import { CUSTOM_ELEMENTS_SCHEMA, Component, computed, input, linkedSignal, output } from '@angular/core';
import { Button } from '../button/button';
import { formatDay } from '../format';
import { addMonths, clampDay, pragueDay, realDay } from './day';

const monthName = new Intl.DateTimeFormat('cs-CZ', { month: 'long', timeZone: 'UTC' });

/**
 * A month of days from Monday, with today marked, that chooses a day between `min` and `max`; days go in and out in
 * the API's form, `2026-12-08`. The arrows move by a month and by a year; the keyboard moves as cally's grid does.
 */
// The range of two months is deferred until its field needs it; it takes calendar-range in place of calendar-date.
@Component({
  selector: 'app-calendar',
  imports: [Button],
  templateUrl: './calendar.html',
  styleUrl: './calendar.css',
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
})
export class Calendar {
  readonly value = input('');
  readonly min = input<string>();
  readonly max = input<string>();
  readonly valueChange = output<string>();

  protected readonly today = pragueDay(new Date());
  // A value or a limit that is no real day, such as one from the address, counts as unset.
  protected readonly day = computed(() => realDay(this.value()) ?? '');
  protected readonly from = computed(() => realDay(this.min()));
  protected readonly to = computed(() => realDay(this.max()));
  /** The day the keyboard is on; its month is the one shown. */
  protected readonly focused = linkedSignal(() => clampDay(this.day() || this.today, this.from(), this.to()));
  protected readonly month = computed(() => monthName.format(new Date(`${this.focused()}T00:00:00Z`)));
  protected readonly year = computed(() => this.focused().slice(0, 4));
  protected readonly todayAllowed = computed(() => clampDay(this.today, this.from(), this.to()) === this.today);
  protected readonly formatDay = formatDay;

  /** Whether moving by `months` reaches another month inside the limits. */
  protected canMove(months: number): boolean {
    return this.moved(months).slice(0, 7) !== this.focused().slice(0, 7);
  }

  protected move(months: number): void {
    this.focused.set(this.moved(months));
  }

  protected focusDay(event: Event): void {
    if (event instanceof CustomEvent && event.detail instanceof Date)
      this.focused.set(event.detail.toISOString().slice(0, 10));
  }

  protected choose(event: Event): void {
    const target = event.target;
    if (target instanceof HTMLElement && 'value' in target && typeof target.value === 'string' && target.value) {
      this.valueChange.emit(target.value);
    }
  }

  private moved(months: number): string {
    return clampDay(addMonths(this.focused(), months), this.from(), this.to());
  }
}
