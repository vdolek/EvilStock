// The one place that formats numbers, dates and sizes for display.

const integer = new Intl.NumberFormat('cs-CZ', { maximumFractionDigits: 0 });
const dateTime = new Intl.DateTimeFormat('cs-CZ', {
  day: 'numeric',
  month: 'numeric',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});
const time = new Intl.DateTimeFormat('cs-CZ', { hour: '2-digit', minute: '2-digit' });

/** A whole number with a space between thousands: `1 204`. */
export function formatCount(value: number): string {
  return integer.format(value);
}

/** A calendar day of the API, `2026-12-08`, as `8. 12. 2026`. */
export function formatDay(day: string): string {
  const [year, month, date] = day.split('-').map(Number);
  return `${String(date)}. ${String(month)}. ${String(year)}`;
}

/** The local calendar day of a moment: `8. 12. 2026`. */
export function formatDate(moment: Date): string {
  return `${String(moment.getDate())}. ${String(moment.getMonth() + 1)}. ${String(moment.getFullYear())}`;
}

/** A moment of the API in local time: `8. 12. 2026 22:15`. */
export function formatDateTime(moment: string | Date): string {
  return dateTime.format(new Date(moment)).replace(/\s+/g, ' ');
}

/** The local time of a moment of the API: `22:15`. */
export function formatTime(moment: string): string {
  return time.format(new Date(moment));
}

/** A size in bytes, rounded: `412 kB`, `5 MB`. */
export function formatBytes(bytes: number): string {
  if (bytes < 1000) return `${String(bytes)} B`;
  if (bytes < 1_000_000) return `${integer.format(bytes / 1000)} kB`;
  return `${integer.format(bytes / 1_000_000)} MB`;
}

/** The Czech form for a count: `one` for 1, `few` for 2 to 4, `many` otherwise. */
export function plural(count: number, one: string, few: string, many: string): string {
  if (count === 1) return one;
  if (count >= 2 && count <= 4) return few;
  return many;
}
