/** Days of a daily series from which a chart draws one point a week. */
const weeklyFrom = 732;

/**
 * The indexes a long daily series is drawn at: its first and last day, every Sunday and the `pinned` days. None where
 * the series is shorter or its days are not consecutive.
 */
export function weekSample(days: readonly string[], pinned: Iterable<number>): number[] | undefined {
  if (days.length < weeklyFrom || dayNumber(days[days.length - 1]) - dayNumber(days[0]) !== days.length - 1)
    return undefined;
  const kept = new Set([0, days.length - 1, ...pinned]);
  days.forEach((day, index) => {
    if (new Date(`${day}T00:00:00Z`).getUTCDay() === 0) kept.add(index);
  });
  return [...kept].filter((index) => index >= 0 && index < days.length).sort((a, b) => a - b);
}

function dayNumber(day: string | undefined): number {
  return Date.parse(`${day ?? ''}T00:00:00Z`) / 86_400_000;
}
