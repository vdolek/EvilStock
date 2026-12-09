import { type HttpResourceRef } from '@angular/common/http';
import { type Signal, computed, effect, untracked } from '@angular/core';
import type { PriceDownloadStateItem } from '../../api/generated/model';

const pollMilliseconds = 3000;

/**
 * Whether a download of newly imported data is pending; reloads the state every few seconds until it ends, then
 * calls `finished`.
 */
export function followPendingDownload(
  state: HttpResourceRef<PriceDownloadStateItem | undefined>,
  finished: () => void,
): Signal<boolean> {
  let wasPending = false;

  effect((onCleanup) => {
    if (!state.hasValue() || state.isLoading()) return;
    const pending = state.value().pending;
    if (wasPending && !pending) untracked(finished);
    wasPending = pending;
    if (!pending) return;
    const timer = setTimeout(() => {
      state.reload();
    }, pollMilliseconds);
    onCleanup(() => {
      clearTimeout(timer);
    });
  });

  return computed(() => state.hasValue() && state.value().pending);
}
