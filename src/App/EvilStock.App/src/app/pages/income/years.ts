import type { IncomeMonthItem } from '../../api/generated/model';
import { formatShortDay } from '../../ui/format';

/** The income of each kind. */
export type IncomeKinds = Pick<IncomeMonthItem, 'dividends' | 'interest' | 'staking'>;

/** The income of a calendar year: what the range holds, and the forecast of the months after it. */
export interface IncomeYear {
  year: number;
  /** The first and the last day of the range in the year; none for a year of the forecast alone. */
  from?: string;
  to?: string;
  actual?: IncomeKinds;
  forecast?: IncomeKinds;
  withheldTax: number;
  total: number;
  /**
   * The change of the total against the year before, as a ratio; only where both years run from January to December,
   * the running month counted whole.
   */
  change?: number;
}

const kinds = (): IncomeKinds => ({ dividends: 0, interest: 0, staking: 0 });

function add(sum: IncomeKinds, month: IncomeMonthItem): void {
  sum.dividends += month.dividends;
  sum.interest += month.interest;
  sum.staking += month.staking;
}

export function kindsTotal(value: IncomeKinds): number {
  return value.dividends + value.interest + value.staking;
}

/** Sums the months of the range and of the forecast by calendar year. */
export function incomeYears(months: readonly IncomeMonthItem[]): IncomeYear[] {
  /** `first` is the first day of the year's first month, `last` of its last month, `end` the last month's last day. */
  const years: (IncomeYear & { first: string; last: string; end: string })[] = [];
  // Only a range ending today has a forecast; its running month counts whole.
  const running = months.some((month) => month.forecast);
  for (const month of months) {
    const year = Number(month.from.slice(0, 4));
    let entry = years.at(-1);
    if (entry?.year !== year) {
      entry = { year, first: month.from, last: month.from, end: month.to, withheldTax: 0, total: 0 };
      years.push(entry);
    }
    entry.last = month.from;
    entry.end = month.to;
    if (month.forecast) {
      add((entry.forecast ??= kinds()), month);
    } else {
      add((entry.actual ??= kinds()), month);
      entry.from ??= month.from;
      entry.to = month.to;
      entry.withheldTax += month.withheldTax ?? 0;
    }
    entry.total += kindsTotal(month);
  }
  const whole = (entry: { year: number; first: string; last: string; end: string }) =>
    entry.first === `${String(entry.year)}-01-01` &&
    (entry.end === `${String(entry.year)}-12-31` || (running && entry.last === `${String(entry.year)}-12-01`));
  return years.map(({ first, last, end, ...year }, index) => {
    const before = index > 0 ? years[index - 1] : undefined;
    return before && whole(before) && whole({ year: year.year, first, last, end }) && before.total > 0
      ? { ...year, change: year.total / before.total - 1 }
      : year;
  });
}

/** The axis label of a year, its part on a second line: `2027\nodhad`, `2026\n(do 18. 12.)`, `2022\n(od 15. 3.)`, `2025`. */
export function yearLabel(year: IncomeYear): string {
  const name = String(year.year);
  if (!year.from || !year.to) return `${name}\nodhad`;
  const cutStart = year.from !== `${name}-01-01`;
  const cutEnd = year.to !== `${name}-12-31`;
  if (cutStart && cutEnd) return `${name}\n(${formatShortDay(year.from)} – ${formatShortDay(year.to)})`;
  if (cutStart) return `${name}\n(od ${formatShortDay(year.from)})`;
  if (cutEnd) return `${name}\n(do ${formatShortDay(year.to)})`;
  return name;
}
