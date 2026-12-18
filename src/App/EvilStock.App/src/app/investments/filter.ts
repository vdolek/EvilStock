import type { ParamMap, Params } from '@angular/router';
import type { IconName } from '../ui/icon/icons';
import { Period, periods } from './period';

export type Mode = 'tags' | 'portfolios';

export const tableViews = ['groups', 'portfolios', 'assets'] as const;

/** What the overview's table lists: the tags or portfolios by the mode, the portfolios in the tag mode, or the assets. */
export type TableView = (typeof tableViews)[number];

export const chartViews = ['value', 'profit', 'return', 'deposits'] as const;

/** What the overview's chart shows: the value, the profit, the time-weighted return or the deposits by month. */
export type ChartView = (typeof chartViews)[number];

export const assetGroups = ['securities', 'crypto', 'cash'] as const;

/** The kinds of assets the assets table filters by: stocks and funds, crypto, cash. */
export type AssetGroup = (typeof assetGroups)[number];

/** The currency filter's value for the coins, beside the codes of the currencies. */
export const cryptoCurrency = 'crypto';

const currencyIcons: Partial<Record<string, IconName>> = {
  CZK: 'currency-krone-czech',
  EUR: 'currency-euro',
  USD: 'currency-dollar',
  GBP: 'currency-pound',
  [cryptoCurrency]: 'currency-bitcoin',
};

/** The icon of a currency filter's value. */
export function currencyIcon(currency: string): IconName {
  return currencyIcons[currency] ?? 'currency';
}

const leadingCurrencies = ['CZK', 'EUR', 'USD'];

/** The order of the currency filter: koruna, euro, dollar, the other codes alphabetically, the coins last. */
export function compareCurrencies(a: string, b: string): number {
  const rank = (currency: string) =>
    currency === cryptoCurrency ? 4 : leadingCurrencies.includes(currency) ? leadingCurrencies.indexOf(currency) : 3;
  return rank(a) - rank(b) || a.localeCompare(b);
}

/** The selection of an investment page as its address holds it; a missing part is the default. */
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
  /** The chart's view; none means the value. */
  chart?: ChartView;
  /** The value chart adds back what left the selection in the period. */
  addOutflows?: boolean;
  /** The overview's table; none means the tags or portfolios by the mode. */
  table?: TableView;
  /** The kinds the assets table shows; none means every kind. */
  kinds?: ReadonlySet<AssetGroup>;
  /** The currencies the assets table shows, by code or `crypto`; none means every currency. */
  currencies?: ReadonlySet<string>;
}

export function readFilter(params: ParamMap): Filter {
  const mode = params.get('mode');
  const period = params.get('period');
  const chart = params.get('chart');
  const table = params.get('table');
  const currencies =
    params
      .get('currencies')
      ?.split(',')
      .filter((currency) => currency !== '') ?? [];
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
    chart: chartViews.find((known) => known !== 'value' && known === chart),
    addOutflows: params.get('outflows') === 'added' ? true : undefined,
    table: tableViews.find((known) => known !== 'groups' && known === table),
    kinds: kinds(params.get('kinds')),
    currencies: currencies.length > 0 ? new Set(currencies) : undefined,
  };
}

/** The known kinds of a list; none for an empty or unknown one. */
function kinds(value: string | null): ReadonlySet<AssetGroup> | undefined {
  const known = new Set(assetGroups.filter((group) => value?.split(',').includes(group)));
  return known.size > 0 ? known : undefined;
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
    chart: filter.chart === 'value' ? null : (filter.chart ?? null),
    outflows: filter.addOutflows ? 'added' : null,
    table: filter.table === 'groups' ? null : (filter.table ?? null),
    kinds: filter.kinds?.size ? assetGroups.filter((group) => filter.kinds?.has(group)).join(',') : null,
    currencies: filter.currencies?.size ? [...filter.currencies].sort(compareCurrencies).join(',') : null,
  };
}
