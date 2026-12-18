import type { Params } from '@angular/router';
import type { AllocationItem, AllocationPartItem, CurrencyEffectPartItem } from '../../api/generated/model';
import { AssetKind } from '../../api/generated/model';
import { type AssetGroup, cryptoCurrency, currencyIcon } from '../../investments/filter';
import { type PortfolioNames, platformNames } from '../../investments/names';
import { untaggedName } from '../../investments/selection';
import { assetKindNames } from '../../investments/assets-table/assets-table';
import { formatCount, plural } from '../../ui/format';
import type { IconName } from '../../ui/icon/icons';
import type { SplitBy } from './allocation-state';

/** The parts with a colour of their own; the rest share the colour of Ostatní. */
export const toneLimit = 8;

/** The key of Ostatní, the parts folded past the limit. */
export const otherKey = 'other';

/** A part of the allocation as a row of the list. */
export interface PartRow {
  readonly key: string;
  readonly name: string;
  readonly detail: string;
  /** The value of the part's cash, which the detail names after itself. */
  readonly cash?: number;
  readonly icon?: IconName;
  readonly value: number;
  /** The value over the selection's value. */
  readonly share: number;
  /** The tone class of its colour. */
  readonly tone: string;
  /** None of cash split by asset, which has no detail. */
  readonly link?: { readonly commands: readonly string[]; readonly queryParams: Params };
}

/** The list of the parts: those shown, and past the limit the rest folded into Ostatní. */
export interface Breakdown {
  /** Every part in the order of the response, also those worth nothing at the end. */
  readonly parts: readonly PartRow[];
  readonly rows: readonly PartRow[];
  readonly rest: readonly PartRow[];
  /** The sum of the rest; none where nothing is folded. */
  readonly other?: { readonly value: number; readonly share: number };
  /** The parts split the value without overlap into few enough for a donut. */
  readonly donut: boolean;
  /** The sum of the shares, above one where tags overlap. */
  readonly shareSum: number;
}

/** What a row needs beyond the response: the names as shown and the queries of its links. */
export interface PartContext {
  readonly by: SplitBy;
  readonly names: PortfolioNames;
  /** The query of the selection and period, for a link to a detail or Přehled. */
  readonly selection: Params;
  /** The query of Přehled with these portfolios checked in the portfolio mode, in the same period. */
  portfolios(ids: readonly string[]): Params;
}

export const kindNames: Record<AssetKind, string> = {
  [AssetKind.Fund]: 'ETF a fondy',
  [AssetKind.Stock]: 'Akcie',
  [AssetKind.Crypto]: 'Krypto',
  [AssetKind.Currency]: 'Hotovost',
};

const kindTones: Record<AssetKind, number> = {
  [AssetKind.Fund]: 1,
  [AssetKind.Stock]: 2,
  [AssetKind.Crypto]: 3,
  [AssetKind.Currency]: 4,
};

/** The currencies with a colour of their own; the others take the next colours in their order. */
const currencyTones: Partial<Record<string, number>> = { CZK: 1, EUR: 2, Crypto: 3, USD: 4 };

const kindGroups: Record<AssetKind, AssetGroup> = {
  [AssetKind.Fund]: 'securities',
  [AssetKind.Stock]: 'securities',
  [AssetKind.Crypto]: 'crypto',
  [AssetKind.Currency]: 'cash',
};

const kindDetails: Record<AssetKind, string> = {
  [AssetKind.Fund]: 'Fondy a ETF',
  [AssetKind.Stock]: 'Jednotlivé akcie',
  [AssetKind.Crypto]: 'Kryptoměny',
  [AssetKind.Currency]: 'Koruny a cizí měny',
};

/** The allocation's parts as rows; past the limit, except of the overlapping tags, the rest folds into Ostatní. */
export function breakdown(item: AllocationItem, context: PartContext): Breakdown {
  const share = (value: number) => (item.total === 0 ? 0 : value / item.total);
  const effects = new Map(item.currencyEffect?.parts.map((part) => [part.key, part]));
  const otherCurrencies = item.parts.filter((part) => currencyTones[part.key] === undefined).map((part) => part.key);
  // The other currencies take the colours from the fifth on, then those of the fixed currencies that are absent.
  const taken = new Set(item.parts.map((part) => currencyTones[part.key]));
  const freeTones = [5, 6, 7, 8, 1, 2, 3, 4].filter((tone) => !taken.has(tone));
  const toneOf = (part: AllocationPartItem, index: number) => {
    if (context.by === 'kind' && part.kind) return kindTones[part.kind];
    if (context.by === 'currency')
      return currencyTones[part.key] ?? freeTones.at(otherCurrencies.indexOf(part.key)) ?? toneLimit + 1;
    return index + 1;
  };
  const all = item.parts.map((part, index): PartRow => {
    const tone = toneOf(part, index);
    return {
      ...describe(part, context, effects.get(part.key)),
      key: part.key,
      value: part.value,
      share: share(part.value),
      tone: tone <= toneLimit ? `part-${String(tone)}` : 'part-other',
    };
  });
  // A part worth nothing at the end keeps its colour for the chart but has no row; past the limit the parts fold
  // into Ostatní as the chart folds them, except of the overlapping tags.
  const shown = (rows: readonly PartRow[]) => rows.filter((row) => Math.round(row.value) !== 0);
  const folds = context.by !== 'tag';
  const rows = shown(folds ? all.slice(0, toneLimit) : all);
  const rest = folds ? shown(all.slice(toneLimit)) : [];
  const restValue = rest.reduce((sum, row) => sum + row.value, 0);
  return {
    parts: all,
    rows,
    rest,
    other: rest.length > 0 ? { value: restValue, share: share(restValue) } : undefined,
    donut: folds && rest.length === 0 && rows.length > 0,
    shareSum: [...rows, ...rest].reduce((sum, row) => sum + row.share, 0),
  };
}

/** The name of a currency part: `Euro (EUR)`, or `Krypto`. */
export function currencyName(part: Pick<AllocationPartItem, 'key' | 'name' | 'symbol'>): string {
  if (part.key === 'Crypto') return 'Krypto';
  const symbol = part.symbol ?? part.key;
  return part.name && part.name !== symbol ? `${part.name} (${symbol})` : symbol;
}

function describe(
  part: AllocationPartItem,
  context: PartContext,
  effect: CurrencyEffectPartItem | undefined,
): Pick<PartRow, 'name' | 'detail' | 'cash' | 'icon' | 'link'> {
  const ids = part.portfolioIds ?? [];
  const count = `${formatCount(ids.length)} ${plural(ids.length, 'portfolio', 'portfolia', 'portfolií')}`;
  const overview = (queryParams: Params) => ({ commands: ['/'], queryParams });
  switch (context.by) {
    case 'kind': {
      const kind = part.kind ?? AssetKind.Stock;
      return {
        name: kindNames[kind],
        detail: kindDetails[kind],
        link: overview({ ...context.selection, table: 'assets', kinds: kindGroups[kind] }),
      };
    }
    case 'currency': {
      const currency = part.key === 'Crypto' ? cryptoCurrency : part.key;
      const assets = effect?.assetCount ?? 0;
      return {
        name: currencyName(part),
        detail: `${formatCount(assets)} ${plural(assets, 'aktivum', 'aktiva', 'aktiv')}`,
        cash: effect && Math.round(effect.cash) !== 0 && part.key !== 'Crypto' ? effect.cash : undefined,
        icon: currencyIcon(currency),
        link: overview({ ...context.selection, table: 'assets', currencies: currency }),
      };
    }
    case 'platform': {
      const platform = part.platform ?? 'Portu';
      return { name: platformNames[platform], detail: count, link: overview(context.portfolios(ids)) };
    }
    case 'account': {
      const platform = part.platform ?? 'Portu';
      const account = part.account ?? '';
      return {
        name: context.names.hidesAccount(platform) ? platformNames[platform] : account,
        detail: `${platformNames[platform]} · ${count}`,
        link: overview(context.portfolios(ids)),
      };
    }
    case 'tag':
      return {
        name: part.name ?? untaggedName,
        detail: count,
        link: { commands: ['/tags', part.key], queryParams: context.selection },
      };
    case 'portfolio': {
      const shown = context.names.portfolio(part.platform ?? 'Portu', part.account ?? '', part.name ?? '');
      return {
        name: shown.name,
        detail: shown.where,
        link: { commands: ['/portfolios', part.key], queryParams: context.selection },
      };
    }
    case 'asset': {
      const symbol = part.symbol ?? '';
      return {
        name: part.name && part.name !== symbol ? `${part.name} (${symbol})` : symbol,
        detail: part.kind ? assetKindNames[part.kind] : '',
        link:
          part.kind === AssetKind.Currency
            ? undefined
            : { commands: ['/assets', part.key], queryParams: context.selection },
      };
    }
  }
}
