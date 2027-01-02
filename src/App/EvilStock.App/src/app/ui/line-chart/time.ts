/**
 * A sampled chart keeps uneven days, so its axis is measured in days: `days` holds the day of each drawn index,
 * counted from the first.
 */
export function drawnAtDay(days: readonly number[], day: number): number {
  const next = days.findIndex((candidate) => candidate >= day);
  if (next < 0) return days.length - 1;
  if (next === 0) return 0;
  const before = days[next - 1];
  return next - 1 + (day - before) / (days[next] - before);
}

/** The values as the series of a sampled chart takes them: each with its day, so the axis spaces them in time. */
export function byDay<T>(days: readonly number[] | undefined, values: readonly T[]): (T | [number, T])[] {
  return days ? values.map((value, index): [number, T] => [days[index], value]) : [...values];
}
