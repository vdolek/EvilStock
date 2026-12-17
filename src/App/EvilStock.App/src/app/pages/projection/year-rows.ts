import type { ProjectionMonthItem } from '../../api/generated/model';

/** The rows of the table by years: the end of each year and the last day of the range. */
export function yearRows(months: readonly ProjectionMonthItem[]): ProjectionMonthItem[] {
  return months.filter((month, index) => month.day.endsWith('-12-31') || index === months.length - 1);
}
