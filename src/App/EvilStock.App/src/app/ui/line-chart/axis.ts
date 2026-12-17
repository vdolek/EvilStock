const months = ['led', 'úno', 'bře', 'dub', 'kvě', 'čvn', 'čvc', 'srp', 'zář', 'říj', 'lis', 'pro'];

/**
 * The label of each day of the axis, empty where none shows: the day and month for up to two months, the month
 * for up to fourteen, the quarter's month with the year's start as the year for up to four years, the year after.
 * Days a month apart, such as the ends of months, get the year at the first day of each year.
 */
export function axisLabels(days: readonly string[]): string[] {
  const span = days.length;
  const first = days[0];
  const last = days.at(-1);
  if (first && last && (Date.parse(last) - Date.parse(first)) / 86_400_000 > 2 * span) return yearLabels(days);
  return days.map((day, index) => {
    const [year = '', month = '', date = ''] = day.split('-');
    const monthIndex = Number(month) - 1;
    if (span <= 62)
      return index % Math.max(1, Math.ceil(span / 8)) === 0
        ? `${String(Number(date))}. ${String(monthIndex + 1)}.`
        : '';
    if (date !== '01') return '';
    if (span <= 430) return months[monthIndex] ?? '';
    if (monthIndex === 0) return year;
    if (span <= 1500 && monthIndex % 3 === 0) return months[monthIndex] ?? '';
    return '';
  });
}

/** The label of each column of months: every month for up to fourteen, the year at its first month after. */
export function columnLabels(columns: readonly { from: string }[]): string[] {
  return columns.map(({ from }) => {
    const [year = '', month = ''] = from.split('-');
    const monthIndex = Number(month) - 1;
    if (columns.length <= 14) return months[monthIndex] ?? '';
    return monthIndex === 0 ? year : '';
  });
}

/** The year at the first of the days in each year, every year for up to twelve years, else every second or fifth. */
function yearLabels(days: readonly string[]): string[] {
  const years = Number(days.at(-1)?.slice(0, 4)) - Number(days[0]?.slice(0, 4));
  const step = years <= 12 ? 1 : years <= 25 ? 2 : 5;
  return days.map((day, index) => {
    const year = day.slice(0, 4);
    const starts = index > 0 && days[index - 1]?.slice(0, 4) !== year;
    return starts && Number(year) % step === 0 ? year : '';
  });
}
