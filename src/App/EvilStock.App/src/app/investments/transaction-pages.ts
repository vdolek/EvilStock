import { Signal, computed, linkedSignal } from '@angular/core';
import { getTransactionsResource } from '../api/generated';
import type { GetTransactionsParams, TransactionItem, TransactionListItem } from '../api/generated/model';

const pageSize = 50;

const rowKey = (item: TransactionItem): string => item.transactionIds.join();

/** The loaded pages of one query. */
interface Loaded {
  query: string;
  page: number;
  items: TransactionItem[];
}

/**
 * The transactions of a query by pages of 50: the rows of every page loaded, the last answer kept while the next one
 * loads, and the next page on request. A change of the query starts from the first page. Call in an injection context.
 */
export function transactionPages(query: Signal<GetTransactionsParams | undefined>) {
  const page = linkedSignal({ source: query, computation: () => 1 });
  const list = getTransactionsResource(
    computed(() => {
      const value = query();
      return value && { ...value, page: page(), pageSize };
    }),
  );
  const data = linkedSignal<TransactionListItem | undefined, TransactionListItem | undefined>({
    source: () => (list.hasValue() ? list.value() : undefined),
    computation: (value, previous) => value ?? previous?.value,
  });
  const loaded = linkedSignal<TransactionListItem | undefined, Loaded | undefined>({
    source: () => (list.hasValue() && !list.isLoading() ? list.value() : undefined),
    computation: (value, previous) => {
      const key = JSON.stringify(query());
      const current = page();
      if (!value) return previous?.value;
      const kept = previous?.value;
      // A newer answer to a page already shown replaces its rows; the next page is appended to the earlier ones.
      if (kept?.query !== key || (kept.page !== current && kept.page !== current - 1))
        return { query: key, page: current, items: value.items };
      const earlier = kept.items.slice(0, (current - 1) * pageSize);
      const shown = new Set(earlier.map(rowKey));
      return {
        query: key,
        page: current,
        items: [...earlier, ...value.items.filter((item) => !shown.has(rowKey(item)))],
      };
    },
  });
  return {
    list,
    data,
    items: computed(() => loaded()?.items ?? []),
    /** The next page loads; the rows stay usable. */
    loadingMore: computed(() => list.isLoading() && page() > 1),
    /** The whole list loads again. */
    reloading: computed(() => list.isLoading() && page() === 1),
    loadMore: () => {
      page.update((value) => value + 1);
    },
  };
}
