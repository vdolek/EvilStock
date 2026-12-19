import type { ChartSeries } from './line-chart';

/**
 * The colour of an area: the value, the profit or the return; of a bar: the deposits or the outflows; of a dashed
 * line: a scenario of a projection.
 */
export type ChartTone =
  'value' | 'profit' | 'return' | 'deposits' | 'outflows' | 'pessimistic' | 'realistic' | 'optimistic';

export const toneTokens: Record<ChartTone, readonly [line: string, area: string, areaEnd: string]> = {
  value: ['--color-chart-line', '--color-chart-area', '--color-chart-area-end'],
  profit: ['--color-chart-profit', '--color-chart-profit-area', '--color-chart-profit-area-end'],
  return: ['--color-chart-return', '--color-chart-return-area', '--color-chart-return-area-end'],
  deposits: ['--color-chart-deposits', '--color-chart-deposits', '--color-chart-deposits'],
  outflows: ['--color-chart-marker', '--color-chart-marker', '--color-chart-marker'],
  pessimistic: ['--color-scenario-pessimistic', '--color-scenario-pessimistic', '--color-scenario-pessimistic'],
  realistic: ['--color-scenario-realistic', '--color-scenario-realistic', '--color-scenario-realistic'],
  optimistic: ['--color-scenario-optimistic', '--color-scenario-optimistic', '--color-scenario-optimistic'],
};

/** The style of a line by its weight: a bold one is wider with a glow in its colour, a thin one narrower and paler. */
export function lineWeight(color: string, weight: ChartSeries['weight'], width: number) {
  if (weight === 'bold') return { color, width: 3, shadowColor: color, shadowBlur: 10 };
  if (weight === 'thin') return { color, width: 1.5, opacity: 0.8 };
  return { color, width };
}

/** A colour of a token, `#rrggbb`, at a sixth of its opacity; another form as it is. */
export function faded(color: string): string {
  return /^#[\da-f]{6}$/i.test(color) ? `${color}2a` : color;
}
