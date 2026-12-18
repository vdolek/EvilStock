import type { AllocationItem } from '../../api/generated/model';
import { type PartRow, otherKey, toneLimit } from './parts';

/** What the chart of the allocation shows: the parts' shares or their values. */
export type Unit = 'share' | 'value';

/** A part drawn in the chart, by day. */
export interface PartSeries {
  readonly key: string;
  readonly name: string;
  /** The tone class of its colour. */
  readonly tone: string;
  readonly values: readonly number[];
  /** The part's share of each day. */
  readonly shares: readonly number[];
}

/**
 * The first parts and Ostatní by day. Stacked parts share the sum of the day's positive parts and leave a negative
 * part out; overlapping tags share the selection's value of the day.
 */
export function partSeries(item: AllocationItem, parts: readonly PartRow[], tags: boolean): PartSeries[] {
  const drawn = item.parts.slice(0, toneLimit).flatMap((part, index) => {
    const row = parts.at(index);
    return part.values && row ? [{ key: row.key, name: row.name, tone: row.tone, values: part.values }] : [];
  });
  const other = item.other ? [{ key: otherKey, name: 'Ostatní', tone: 'part-other', values: item.other }] : [];
  const series = [...drawn, ...other];
  const wholes = item.days.map((_, day) =>
    tags ? item.totals[day] : series.reduce((sum, part) => sum + Math.max(part.values[day] ?? 0, 0), 0),
  );
  return series.map((part) => ({
    ...part,
    shares: part.values.map((value, day) => {
      const whole = wholes[day] ?? 0;
      return whole > 0 ? (tags ? value : Math.max(value, 0)) / whole : 0;
    }),
  }));
}
