/** Years a daily series must exceed for a chart to draw one point a week. */
const weeklyAfterYears = 2;

/**
 * The indexes a long daily series is drawn at: its first and last day, every Sunday and the `pinned` days. None where
 * the series is shorter or its days are not consecutive.
 */
export function weekSample(days: readonly string[], pinned: Iterable<number>): number[] | undefined {
  if (days.length === 0) return undefined;
  const first = days[0];
  const last = days[days.length - 1];
  if (last <= yearsAfter(first, weeklyAfterYears)) return undefined;
  if (dayNumber(last) - dayNumber(first) !== days.length - 1) return undefined;
  const kept = new Set([0, days.length - 1, ...pinned]);
  days.forEach((day, index) => {
    if (new Date(`${day}T00:00:00Z`).getUTCDay() === 0) kept.add(index);
  });
  return [...kept].filter((index) => index >= 0 && index < days.length).sort((a, b) => a - b);
}

function dayNumber(day: string | undefined): number {
  return Date.parse(`${day ?? ''}T00:00:00Z`) / 86_400_000;
}

/** The day `years` years after `day`; 29 February moves to 1 March. */
function yearsAfter(day: string, years: number): string {
  const date = new Date(`${day}T00:00:00Z`);
  date.setUTCFullYear(date.getUTCFullYear() + years);
  return date.toISOString().slice(0, 10);
}
