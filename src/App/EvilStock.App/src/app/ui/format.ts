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

/** A calendar day of the API without its year: `8. 12.`. */
export function formatShortDay(day: string): string {
  const [, month, date] = day.split('-').map(Number);
  return `${String(date)}. ${String(month)}.`;
}

const monthYear = new Intl.DateTimeFormat('cs-CZ', { month: 'long', year: 'numeric', timeZone: 'UTC' });

/** The month of a calendar day of the API: `Prosinec 2026`. */
export function formatMonth(day: string): string {
  const text = monthYear.format(new Date(`${day.slice(0, 7)}-01T00:00:00Z`));
  return text.charAt(0).toUpperCase() + text.slice(1);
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

const money = new Intl.NumberFormat('cs-CZ', { maximumFractionDigits: 0 });
const signedMoney = new Intl.NumberFormat('cs-CZ', { maximumFractionDigits: 0, signDisplay: 'exceptZero' });
const percent = new Intl.NumberFormat('cs-CZ', {
  style: 'percent',
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
  signDisplay: 'exceptZero',
});
const share = new Intl.NumberFormat('cs-CZ', {
  style: 'percent',
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
});
const annualPercent = new Intl.NumberFormat('cs-CZ', {
  style: 'percent',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
  signDisplay: 'exceptZero',
});
const axisPercent = new Intl.NumberFormat('cs-CZ', {
  style: 'percent',
  maximumFractionDigits: 2,
  signDisplay: 'exceptZero',
});
const compact = new Intl.NumberFormat('cs-CZ', { notation: 'compact', maximumFractionDigits: 1 });

const quantity = new Intl.NumberFormat('cs-CZ', { maximumSignificantDigits: 15 });

/** A quantity of an asset to the digits a number holds: `0,00258111`. */
export function formatQuantity(value: number): string {
  return quantity.format(value);
}

/** Crowns without hellers: `1 486 250 Kč`. */
export function formatMoney(value: number): string {
  return `${money.format(value)} Kč`;
}

const currency = new Intl.NumberFormat('cs-CZ', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** An amount in a currency named by its symbol, with two decimals: `8,40 USD`. */
export function formatCurrency(value: number, symbol: string): string {
  return `${currency.format(value)} ${symbol}`;
}

/** Crowns with a sign: `+274 250 Kč`, `-2 100 Kč`. */
export function formatSignedMoney(value: number): string {
  return `${signedMoney.format(value)} Kč`;
}

/** A fraction as a percentage with a sign and one decimal: `+11,2 %`. */
export function formatPercent(value: number): string {
  return percent.format(value);
}

/** A part of a whole as a percentage with one decimal and no sign: `46,1 %`. */
export function formatShare(value: number): string {
  return share.format(value);
}

/** An annual return with a sign and two decimals: `+9,41 % ročně`. */
export function formatAnnualPercent(value: number): string {
  return `${annualPercent.format(value)} ročně`;
}

/** A percentage with a sign and at most two decimals for a chart axis: `+50 %`, `+0,4 %`. */
export function formatAxisPercent(value: number): string {
  return axisPercent.format(value);
}

/** A short amount for a chart axis: `1,5 mil.`. */
export function formatCompact(value: number): string {
  return compact.format(value);
}
