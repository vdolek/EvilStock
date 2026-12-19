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

/** The same day `months` calendar months earlier; a day the month lacks goes to its last day. */
export function sameDayMonthsBefore(day: string, months: number): string {
  const [year = 0, month = 1, date = 1] = day.split('-').map(Number);
  const first = new Date(Date.UTC(year, month - 1 - months, 1));
  const lastOfMonth = new Date(Date.UTC(first.getUTCFullYear(), first.getUTCMonth() + 1, 0)).getUTCDate();
  first.setUTCDate(Math.min(date, lastOfMonth));
  return first.toISOString().slice(0, 10);
}

/** The day after `day`. */
function nextDay(day: string): string {
  return new Date(Date.parse(day) + 86_400_000).toISOString().slice(0, 10);
}

/** The range ending on `to` that starts the day after the same day `months` months earlier. */
function monthsRange(to: string, months: number): Range {
  const from = nextDay(sameDayMonthsBefore(to, months));
  return { from: from < firstDay ? firstDay : from, to };
}

/** The range of a period ending on `to`; a custom period starts on `customFrom`. */
export function periodRange(period: Period, to: string, customFrom: string): Range {
  switch (period) {
    case 'start':
      return { to };
    case 'year':
      return { from: `${to.slice(0, 4)}-01-01`, to };
    case 'months12':
      return monthsRange(to, 12);
    case 'months3':
      return monthsRange(to, 3);
    case 'month':
      return monthsRange(to, 1);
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
