export type Period = 'start' | 'year' | 'months12' | 'custom';

/** The query range: no `from` starts at the selection's first transaction. */
export interface Range {
  from?: string;
  to: string;
}

export const firstDay = '2000-01-01';

/** The local calendar day of a moment as the API writes it: `2026-12-08`. */
export function isoDay(moment: Date): string {
  const month = String(moment.getMonth() + 1).padStart(2, '0');
  const date = String(moment.getDate()).padStart(2, '0');
  return `${String(moment.getFullYear())}-${month}-${date}`;
}

/** The same day a year earlier; 29 February goes to 28 February. */
export function yearBefore(day: string): string {
  const [year = 0, month = 1, date = 1] = day.split('-').map(Number);
  const lastOfMonth = new Date(Date.UTC(year - 1, month, 0)).getUTCDate();
  return `${String(year - 1)}-${String(month).padStart(2, '0')}-${String(Math.min(date, lastOfMonth)).padStart(2, '0')}`;
}

/** The range of a period ending on `to`; a custom period starts on `customFrom`. */
export function periodRange(period: Period, to: string, customFrom: string): Range {
  switch (period) {
    case 'start':
      return { to };
    case 'year':
      return { from: `${to.slice(0, 4)}-01-01`, to };
    case 'months12':
      return { from: yearBefore(to), to };
    case 'custom':
      return { from: customFrom, to };
  }
}

/** The whole days from `from` to `to`. */
export function daysBetween(from: string, to: string): number {
  return (Date.parse(to) - Date.parse(from)) / 86_400_000;
}
