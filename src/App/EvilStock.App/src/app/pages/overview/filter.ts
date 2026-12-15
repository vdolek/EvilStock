import type { ParamMap, Params } from '@angular/router';
import { Period, periods } from './period';

export type Mode = 'tags' | 'portfolios';

/** The overview's selection as its address holds it; a missing part is the default. */
export interface Filter {
  mode?: Mode;
  /** The checked tags; none checked selects every portfolio. */
  tags?: ReadonlySet<string>;
  /** The checked portfolios; none checked selects every portfolio. */
  portfolios?: ReadonlySet<string>;
  period: Period;
  from?: string;
  /** The last day of a custom period; none means today. Every other period ends today. */
  to?: string;
}

export function readFilter(params: ParamMap): Filter {
  const mode = params.get('mode');
  const period = params.get('period');
  const list = (name: string) => {
    const value = params.get(name);
    return value === null ? undefined : new Set(value.split(',').filter((id) => id !== ''));
  };
  return {
    mode: mode === 'tags' || mode === 'portfolios' ? mode : undefined,
    tags: list('tags'),
    portfolios: list('portfolios'),
    period: periods.find((known) => known === period) ?? 'start',
    from: params.get('from') ?? undefined,
    to: period === 'custom' ? (params.get('to') ?? undefined) : undefined,
  };
}

/** The query of a filter: a default leaves its parameter out. */
export function filterParams(filter: Filter): Params {
  return {
    mode: filter.mode ?? null,
    tags: filter.tags ? [...filter.tags].join(',') : null,
    portfolios: filter.portfolios ? [...filter.portfolios].join(',') : null,
    period: filter.period === 'start' ? null : filter.period,
    from: filter.period === 'custom' ? (filter.from ?? null) : null,
    to: filter.period === 'custom' ? (filter.to ?? null) : null,
  };
}
