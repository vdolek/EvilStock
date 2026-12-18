import type { AllocationItem, CurrencyEffectItem } from '../../api/generated/model';
import type { PartRow } from './parts';

/** A currency of the profit's split: its rates, value and the three parts of its profit. */
export interface EffectRow {
  readonly key: string;
  /** The code of the currency, or `Krypto`. */
  readonly name: string;
  readonly tone: string;
  readonly rateFrom?: number;
  readonly rateTo?: number;
  /** The move of the rate as a fraction of the first one; none without both rates. */
  readonly change?: number;
  readonly value: number;
  readonly profit: number;
  readonly price: number;
  readonly income: number;
  /** None of the koruna and the coins, which have no rate. */
  readonly fx?: number;
}

/** The currency effect as rows: the foreign currencies in the order of the parts, then the koruna and the coins. */
export function effectRows(item: AllocationItem, parts: readonly PartRow[]): EffectRow[] {
  const effect = item.currencyEffect;
  if (!effect) return [];
  const byKey = new Map(parts.map((part) => [part.key, part]));
  const rows = effect.parts.map((part): EffectRow => {
    const shown = byKey.get(part.key);
    const rateFrom = part.rateFrom ?? undefined;
    const rateTo = part.rateTo ?? undefined;
    return {
      key: part.key,
      name: part.key === 'Crypto' ? 'Krypto' : part.key,
      tone: shown?.tone ?? 'part-other',
      rateFrom,
      rateTo,
      change: rateFrom && rateTo !== undefined ? rateTo / rateFrom - 1 : undefined,
      value: shown?.value ?? 0,
      profit: part.profit,
      price: part.price,
      income: part.income,
      fx: part.fx ?? undefined,
    };
  });
  const last = (row: EffectRow) => (row.key === 'Crypto' ? 2 : row.key === 'CZK' ? 1 : 0);
  return rows
    .map((row, index) => ({ row, index }))
    .sort((a, b) => last(a.row) - last(b.row) || a.index - b.index)
    .map(({ row }) => row);
}

/** The sum of the rows. */
export function effectTotal(effect: CurrencyEffectItem, total: number): Omit<EffectRow, 'key' | 'name' | 'tone'> {
  return { value: total, profit: effect.profit, price: effect.price, income: effect.income, fx: effect.fx };
}
