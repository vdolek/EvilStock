export type SortDirection = 'ascending' | 'descending';

export interface Sort {
  readonly column: string;
  readonly direction: SortDirection;
}

export type SortValue = string | number | null | undefined;

/** The sort after a click on a column: the same column reverses, another one starts in its first direction. */
export function toggleSort(sort: Sort | undefined, column: string, first: SortDirection): Sort {
  if (sort?.column !== column) return { column, direction: first };
  return { column, direction: sort.direction === 'ascending' ? 'descending' : 'ascending' };
}

/** Rows ordered by one value; rows without a value go last in both directions and equal rows keep their order. */
export function sortRows<T>(rows: readonly T[], direction: SortDirection, value: (row: T) => SortValue): T[] {
  const sign = direction === 'ascending' ? 1 : -1;
  return rows
    .map((row, index) => ({ row, index, key: value(row) }))
    .sort((a, b) => {
      if (a.key === null || a.key === undefined) return b.key === null || b.key === undefined ? a.index - b.index : 1;
      if (b.key === null || b.key === undefined) return -1;
      const order = compare(a.key, b.key);
      return order === 0 ? a.index - b.index : sign * order;
    })
    .map((entry) => entry.row);
}

const collator = new Intl.Collator('cs');

function compare(a: string | number, b: string | number): number {
  if (typeof a === 'number' && typeof b === 'number') return a - b;
  return collator.compare(String(a), String(b));
}
