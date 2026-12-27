// The one place that formats numbers, dates and sizes for display.
// Amounts and quantities show multiplied by the factor of the private mode's sample amounts; prices of one piece do not.

import { amountScale, scaled } from './private/amount-scale';

const integer = new Intl.NumberFormat('cs-CZ', { maximumFractionDigits: 0 });
const dateTime = new Intl.DateTimeFormat('cs-CZ', {
  day: 'numeric',
  month: 'numeric',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});
const time = new Intl.DateTimeFormat('cs-CZ', { hour: '2-digit', minute: '2-digit' });

const momentToSeconds = new Intl.DateTimeFormat('cs-CZ', {
  day: 'numeric',
  month: 'numeric',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
});

/** A local moment to the second: `27. 12. 2026 23:04:12`. */
export function formatMomentToSeconds(value: Date): string {
  return momentToSeconds.format(value);
}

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
  return dateTime.format(new Date(moment)).replace(/\s+/g, '\u00a0');
}

/** The local time of a moment of the API: `22:15`. */
export function formatTime(moment: string): string {
  return time.format(new Date(moment));
}

/** A size in bytes, rounded: `412 kB`, `5 MB`. */
export function formatBytes(bytes: number): string {
  if (bytes < 1000) return `${String(bytes)}\u00a0B`;
  if (bytes < 1_000_000) return `${integer.format(bytes / 1000)}\u00a0kB`;
  return `${integer.format(bytes / 1_000_000)}\u00a0MB`;
}

/** The Czech form for a count: `one` for 1, `few` for 2 to 4, `many` otherwise. */
export function plural(count: number, one: string, few: string, many: string): string {
  if (count === 1) return one;
  if (count >= 2 && count <= 4) return few;
  return many;
}

// Below a size a number keeps significant digits instead of decimals; a nonzero number never shows as zero.
// A smaller remainder of a calculation is zero.
const noise = 1e-9;

function number(options: Intl.NumberFormatOptions): Intl.NumberFormat {
  return new Intl.NumberFormat('cs-CZ', options);
}

const money = number({ maximumFractionDigits: 0 });
const hellers = number({ minimumFractionDigits: 2, maximumFractionDigits: 2 });
const twoDigits = number({ maximumSignificantDigits: 2 });
const fourDigits = number({ maximumSignificantDigits: 4 });
const quantity = number({ maximumFractionDigits: 4 });
const exactQuantity = number({ maximumSignificantDigits: 15 });

/** Crowns from 100 Kč, hellers below where there are any, two significant digits below a heller. */
function crowns(value: number): string {
  const size = Math.abs(value);
  if (size < noise) return money.format(0);
  if (size >= 100) return money.format(value);
  if (size < 0.01) return twoDigits.format(value);
  return Math.round(value * 100) % 100 === 0 ? money.format(value) : hellers.format(value);
}

/** A quantity of an asset to four decimals, below one to four significant digits: `12,1235`, `0,002581`. */
export function formatQuantity(value: number): string {
  const shown = scaled(value);
  return (Math.abs(shown) < 1 ? fourDigits : quantity).format(shown);
}

/** A quantity of an asset to the digits a number holds: `0,00258111`; a sample quantity as `formatQuantity`. */
export function formatExactQuantity(value: number): string {
  // A sample quantity has no exact digits to show.
  return amountScale() === 1 ? exactQuantity.format(value) : formatQuantity(value);
}

/** Crowns from 100 Kč, hellers below where there are any: `1 486 250 Kč`, `49 Kč`, `0,40 Kč`, `0,0012 Kč`. */
export function formatMoney(value: number): string {
  return `${crowns(scaled(value))}\u00a0Kč`;
}

/** Crowns with a sign, rounded as `formatMoney`: `+274 250 Kč`, `-2 100 Kč`, `+1,23 Kč`. */
export function formatSignedMoney(value: number): string {
  const text = crowns(scaled(value));
  return `${value > 0 && text !== '0' ? '+' : ''}${text}\u00a0Kč`;
}

/** A price of one piece in crowns, whole crowns or four significant digits: `1 451 Kč`, `84,37 Kč`, `0,4012 Kč`. */
export function formatUnitPrice(value: number): string {
  return `${(Math.abs(value) < 1000 ? fourDigits : money).format(value)}\u00a0Kč`;
}

const rate = number({ minimumFractionDigits: 3, maximumFractionDigits: 3 });

/** An exchange rate in crowns for one unit, three decimals: `25,180`. */
export function formatRate(value: number): string {
  return rate.format(value);
}

/** An amount in a currency named by its symbol, two decimals, below a cent two significant digits: `8,40 USD`. */
export function formatCurrency(value: number, symbol: string): string {
  return currencyAmount(scaled(value), symbol);
}

function currencyAmount(value: number, symbol: string): string {
  const size = Math.abs(value);
  return `${(size >= noise && size < 0.01 ? twoDigits : hellers).format(size < noise ? 0 : value)}\u00a0${symbol}`;
}

/** A price of one piece in a currency, two decimals or four significant digits: `60,82 EUR`, `0,4012 USD`. */
export function formatCurrencyUnitPrice(value: number, symbol: string): string {
  if (Math.abs(value) >= 1) return currencyAmount(value, symbol);
  const precise = fourDigits.format(value);
  const decimals = precise.split(',')[1]?.length ?? 0;
  return decimals > 2 ? `${precise}\u00a0${symbol}` : currencyAmount(value, symbol);
}

const percentOptions: Intl.NumberFormatOptions = { style: 'percent', signDisplay: 'exceptZero' };
const percent = number({ ...percentOptions, minimumFractionDigits: 1, maximumFractionDigits: 1 });
const share = number({ style: 'percent', minimumFractionDigits: 1, maximumFractionDigits: 1 });
const smallPercent = number({ ...percentOptions, maximumSignificantDigits: 2 });
const smallShare = number({ style: 'percent', maximumSignificantDigits: 2 });
const annualPercent = number({ ...percentOptions, minimumFractionDigits: 2, maximumFractionDigits: 2 });
const axisPercent = number({ ...percentOptions, maximumFractionDigits: 2 });
const compact = number({ notation: 'compact', maximumFractionDigits: 1 });
const points = number({ signDisplay: 'exceptZero', minimumFractionDigits: 1, maximumFractionDigits: 1 });

/** A fraction below `limit` but not zero: it keeps significant digits instead of decimals. */
function small(value: number, limit: number): boolean {
  const size = Math.abs(value);
  return size >= noise && size < limit;
}

/** A fraction as a percentage with a sign and one decimal, below 1 % two significant digits: `+11,2 %`, `+0,042 %`. */
export function formatPercent(value: number): string {
  return (small(value, 0.01) ? smallPercent : percent).format(Math.abs(value) < noise ? 0 : value);
}

/** A part of a whole as a percentage with one decimal and no sign, below 1 % two significant digits: `46,1 %`. */
export function formatShare(value: number): string {
  return (small(value, 0.01) ? smallShare : share).format(Math.abs(value) < noise ? 0 : value);
}

/** An annual return with a sign and two decimals, below 0,01 % two significant digits: `+9,41 % ročně`. */
export function formatAnnualPercent(value: number): string {
  return `${(small(value, 0.0001) ? smallPercent : annualPercent).format(Math.abs(value) < noise ? 0 : value)} ročně`;
}

/** A difference of two fractions in percentage points with a sign and one decimal: `+3,3 p. b.`, `-1,6 p. b.`. */
export function formatPoints(value: number): string {
  return `${points.format(Math.abs(value) < noise ? 0 : value * 100)}\u00a0p.\u00a0b.`;
}

/** A percentage with a sign and at most two decimals for a chart axis: `+50 %`, `+0,4 %`. */
export function formatAxisPercent(value: number): string {
  return axisPercent.format(value);
}

/** Whole crowns of an amount already shown, such as a sample one or a limit: `100 000 Kč`. */
export function formatShownCrowns(value: number): string {
  return `${money.format(value)}\u00a0Kč`;
}

const tenths = number({ maximumFractionDigits: 1 });

/** A number to one decimal at most: `57,6`. */
export function formatTenths(value: number): string {
  return tenths.format(value);
}

const taxRate = number({ style: 'percent', minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** A tax rate as a fraction, with two decimals: `45,81 %`. */
export function formatTaxRate(value: number): string {
  return taxRate.format(value);
}

/** A short amount for a chart axis: `1,5 mil.`. */
export function formatCompact(value: number): string {
  return compact.format(value);
}
