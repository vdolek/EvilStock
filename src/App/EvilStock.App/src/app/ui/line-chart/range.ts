import { DayRange } from '../calendar/day';

/** The days between two pointed indexes, clamped to the days; none when both point at the same day. */
export function dayRange(days: readonly string[], start: number, end: number): DayRange | undefined {
  if (days.length === 0) return undefined;
  const clamp = (index: number) => Math.min(Math.max(Math.round(index), 0), days.length - 1);
  const [first, last] = [clamp(start), clamp(end)].sort((a, b) => a - b);
  return first === last ? undefined : { from: days[first], to: days[last] };
}

/** The days of the columns between two pointed indexes, clamped to the columns; none when both point at the same column. */
export function columnRange(columns: readonly DayRange[], start: number, end: number): DayRange | undefined {
  if (columns.length === 0) return undefined;
  const clamp = (index: number) => Math.min(Math.max(Math.round(index), 0), columns.length - 1);
  const [first, last] = [clamp(start), clamp(end)].sort((a, b) => a - b);
  return first === last ? undefined : { from: columns[first].from, to: columns[last].to };
}

/** A mouse drag across a chart's days: it starts at a pointed index, follows the pointer and ends in a range. */
export class RangeDrag {
  private indexes?: { start: number; end: number };

  /** The indexes pointed at first and last, while the drag lasts. */
  get span(): { readonly start: number; readonly end: number } | undefined {
    return this.indexes;
  }

  begin(index: number): void {
    this.indexes = { start: index, end: index };
  }

  follow(index: number): void {
    if (this.indexes) this.indexes.end = index;
  }

  /** Drops the drag; its end then chooses nothing. */
  cancel(): void {
    this.indexes = undefined;
  }

  /** The range dragged across `days`, ending at `index` or where the pointer was last. */
  finish(days: readonly string[], index: number | undefined): DayRange | undefined {
    const indexes = this.indexes;
    this.indexes = undefined;
    return indexes && dayRange(days, indexes.start, index ?? indexes.end);
  }
}
