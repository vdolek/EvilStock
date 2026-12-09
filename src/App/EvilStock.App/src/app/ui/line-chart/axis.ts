const months = ['led', 'úno', 'bře', 'dub', 'kvě', 'čvn', 'čvc', 'srp', 'zář', 'říj', 'lis', 'pro'];

/**
 * The label of each day of the axis, empty where none shows: the day and month for up to two months, the month
 * for up to fourteen, the quarter's month with the year's start as the year for up to four years, the year after.
 */
export function axisLabels(days: readonly string[]): string[] {
  const span = days.length;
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
