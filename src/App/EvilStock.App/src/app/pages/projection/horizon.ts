import { addMonths } from '../../ui/calendar/day';
import { lastDayOf } from '../../ui/month-calendar/months';

/** How far the projection reaches: a preset of years after today, or a custom range. */
export type Horizon = '5' | '10' | '20' | 'custom';

export const horizons: readonly Horizon[] = ['5', '10', '20', 'custom'];

/** The longest projection, in years after today. */
export const maxYears = 30;

/** The query range of a projection: no `from` starts at the selection's first transaction. */
export interface ProjectionRange {
  from?: string;
  to: string;
}

/** The last day the projection may reach. */
export function latestEnd(today: string): string {
  return addMonths(today, 12 * maxYears);
}

/** The last day of the month `years` years after today, where a preset ends. */
function presetEnd(today: string, years: number): string {
  return lastDayOf(addMonths(today, 12 * years));
}

/**
 * The range of a horizon: a preset starts at the first transaction and ends on the last day of the month its years
 * after today; a custom one runs from `since`, or the first transaction without it, to `until`, or the end of +10 let.
 */
export function horizonRange(
  horizon: Horizon,
  today: string,
  since: string | undefined,
  until: string | undefined,
): ProjectionRange {
  if (horizon === 'custom')
    return { ...(since === undefined ? {} : { from: since }), to: until ?? presetEnd(today, 10) };
  return { to: presetEnd(today, Number(horizon)) };
}
