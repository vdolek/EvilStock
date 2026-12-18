import type { ChartSeries } from '../../ui/line-chart/line-chart';
import type { IncomeKinds } from './years';

/** A column of the chart: the income the range holds and the forecast, either or both. */
export interface IncomeBar {
  actual?: IncomeKinds;
  forecast?: IncomeKinds;
}

const kindNames: readonly [keyof IncomeKinds, string, string][] = [
  ['dividends', 'Dividendy', '--color-income-dividends'],
  ['interest', 'Úroky', '--color-income-interest'],
  ['staking', 'Staking', '--color-income-staking'],
];

/** The stacked bars of each kind, the forecast hatched on top, and the line of the 12 months' average. */
export function incomeSeries(bars: readonly IncomeBar[], average?: readonly (number | null)[]): ChartSeries[] {
  const series = (part: 'actual' | 'forecast'): ChartSeries[] =>
    kindNames.map(([kind, name, color]) => ({
      name: part === 'actual' ? name : `${name} odhad`,
      kind: 'bar',
      color,
      hatched: part === 'forecast',
      values: bars.map((bar) => bar[part]?.[kind] ?? null),
    }));
  const line: ChartSeries[] = average
    ? [{ name: 'Průměr 12 měsíců', kind: 'line', color: '--color-text', values: average }]
    : [];
  return [...series('actual'), ...series('forecast'), ...line];
}

/** The first column of the forecast alone, before which the chart draws its mark; none without one. */
export function forecastStart(bars: readonly IncomeBar[]): number | undefined {
  const index = bars.findIndex((bar) => bar.actual === undefined && bar.forecast !== undefined);
  return index < 0 ? undefined : index;
}
