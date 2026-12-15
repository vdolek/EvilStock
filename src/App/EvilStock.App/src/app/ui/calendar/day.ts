// Days in the API's form, `2026-12-08`.

const prague = new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Prague' });

/** The day of a moment in Prague, where the server counts days. */
export function pragueDay(moment: Date): string {
  return prague.format(moment);
}

/** The day `months` months away; a date the month lacks becomes its last day. */
export function addMonths(day: string, months: number): string {
  const [year = 0, month = 1, date = 1] = day.split('-').map(Number);
  const target = new Date(Date.UTC(year, month - 1 + months, 1));
  const last = new Date(Date.UTC(target.getUTCFullYear(), target.getUTCMonth() + 1, 0)).getUTCDate();
  target.setUTCDate(Math.min(date, last));
  return target.toISOString().slice(0, 10);
}

/** `text` when it is a real day in the API's form, otherwise undefined. */
export function realDay(text: string | undefined): string | undefined {
  if (!text || !/^\d{4}-\d{2}-\d{2}$/.test(text)) return undefined;
  const moment = new Date(`${text}T00:00:00Z`);
  return !Number.isNaN(moment.getTime()) && moment.toISOString().startsWith(text) ? text : undefined;
}

/** `day` moved inside `min` and `max` where they are set. */
export function clampDay(day: string, min: string | undefined, max: string | undefined): string {
  if (min && day < min) return min;
  if (max && day > max) return max;
  return day;
}
