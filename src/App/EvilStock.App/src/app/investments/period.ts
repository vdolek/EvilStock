export type Period = 'start' | 'year' | 'months12' | 'months3' | 'month' | 'custom';

/** A period in words after an amount: `zisk od začátku`. */
export const periodNames: Record<Period, string> = {
  start: 'od začátku',
  year: 'letos',
  months12: 'za 12 měsíců',
  months3: 'za 3 měsíce',
  month: 'za měsíc',
  custom: 'za období',
};

/** The button that leaves a zoom into the chart, by the period chosen before it. */
export const zoomBackLabels: Record<Period, string> = {
  start: 'Zpět na celé období',
  year: 'Zpět na letošek',
  months12: 'Zpět na 12 měsíců',
  months3: 'Zpět na 3 měsíce',
  month: 'Zpět na měsíc',
  custom: 'Zpět na předchozí období',
};

export const periods: readonly Period[] = ['start', 'year', 'months12', 'months3', 'month', 'custom'];

/** The query range: no `from` starts at the selection's first transaction. */
export interface Range {
  from?: string;
  to: string;
}

export const firstDay = '2000-01-01';

/** The same day a year earlier; 29 February goes to 28 February. */
export function yearBefore(day: string): string {
  const [year = 0, month = 1, date = 1] = day.split('-').map(Number);
  const lastOfMonth = new Date(Date.UTC(year - 1, month, 0)).getUTCDate();
  return `${String(year - 1)}-${String(month).padStart(2, '0')}-${String(Math.min(date, lastOfMonth)).padStart(2, '0')}`;
}

/** The day `days` days before `day`. */
function daysBefore(day: string, days: number): string {
  return new Date(Date.parse(day) - days * 86_400_000).toISOString().slice(0, 10);
}

/** The range of a period ending on `to`; a custom period starts on `customFrom`. */
export function periodRange(period: Period, to: string, customFrom: string): Range {
  switch (period) {
    case 'start':
      return { to };
    case 'year':
      return { from: `${to.slice(0, 4)}-01-01`, to };
    case 'months12': {
      const from = yearBefore(to);
      return { from: from < firstDay ? firstDay : from, to };
    }
    case 'months3': {
      const from = daysBefore(to, 90);
      return { from: from < firstDay ? firstDay : from, to };
    }
    case 'month': {
      const from = daysBefore(to, 30);
      return { from: from < firstDay ? firstDay : from, to };
    }
    case 'custom':
      return { from: customFrom, to };
  }
}

/** Whether `day` is a real day written as the API writes it: `2026-12-08`. */
export function isDay(day: string): boolean {
  const time = Date.parse(day);
  return /^\d{4}-\d{2}-\d{2}$/.test(day) && !Number.isNaN(time) && new Date(time).toISOString().startsWith(day);
}

/** The whole days from `from` to `to`. */
export function daysBetween(from: string, to: string): number {
  return (Date.parse(to) - Date.parse(from)) / 86_400_000;
}
