import { formatShortDay } from '../../ui/format';

/** A calendar year of the period; a cut year says where the period cuts it: `2022 (od 3/2022)`, `2026 (do 17. 12.)`. */
export function yearLabel(year: { year: number; from: string; to: string }): string {
  const start = `${String(year.year)}-01-01`;
  const end = `${String(year.year)}-12-31`;
  if (year.from > start)
    return `${String(year.year)} (od ${String(Number(year.from.slice(5, 7)))}/${String(year.year)})`;
  if (year.to < end) return `${String(year.year)} (do ${formatShortDay(year.to)})`;
  return String(year.year);
}
