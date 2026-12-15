/** A range of days chosen in a chart, from the earlier day to the later one. */
export interface DayRange {
  readonly from: string;
  readonly to: string;
}

/** The days between two pointed indexes, clamped to the days; none when both point at the same day. */
export function dayRange(days: readonly string[], start: number, end: number): DayRange | undefined {
  if (days.length === 0) return undefined;
  const clamp = (index: number) => Math.min(Math.max(Math.round(index), 0), days.length - 1);
  const [first, last] = [clamp(start), clamp(end)].sort((a, b) => a - b);
  return first === last ? undefined : { from: days[first], to: days[last] };
}
