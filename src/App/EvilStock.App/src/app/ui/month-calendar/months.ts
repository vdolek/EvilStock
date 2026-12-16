import { DayRange, clampDay, monthOf } from '../calendar/day';

/** The last day of the month of `day`. */
export function lastDayOf(day: string): string {
  const [year = 0, month = 1] = day.split('-').map(Number);
  return new Date(Date.UTC(year, month, 0)).toISOString().slice(0, 10);
}

/** The days of the months from the month of `first` to the month of `last`, inside `min` and `max`. */
export function monthRange(first: string, last: string, min?: string, max?: string): DayRange {
  const [start, end] = first <= last ? [first, last] : [last, first];
  return { from: clampDay(monthOf(start), min, max), to: clampDay(lastDayOf(end), min, max) };
}

/** Whether a range covers whole months, a month cut only by `min` or `max` counting as whole. */
export function wholeMonths(range: DayRange, min?: string, max?: string): boolean {
  return (
    (range.from === monthOf(range.from) || range.from === min) && (range.to === lastDayOf(range.to) || range.to === max)
  );
}
