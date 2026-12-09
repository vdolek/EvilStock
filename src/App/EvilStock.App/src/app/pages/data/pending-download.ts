import { type HttpResourceRef } from '@angular/common/http';
import { type Signal, computed, effect, untracked } from '@angular/core';
import type { PriceDownloadStateItem } from '../../api/generated/model';

const pollMilliseconds = 3000;

/** A download of newly imported data the page follows. */
export interface PendingDownload {
  /** Whether the state says the download waits or runs. */
  readonly pending: Signal<boolean>;
  /** Calls `finished` at the next state that is not pending, even when no pending state came before it. */
  expect(): void;
}

/**
 * Reloads the price download state every few seconds while a download of newly imported data is pending, also after a
 * failed load, and calls `finished` once it ends.
 */
export function followPendingDownload(
  state: HttpResourceRef<PriceDownloadStateItem | undefined>,
  finished: () => void,
): PendingDownload {
  let wasPending = false;

  effect((onCleanup) => {
    if (state.isLoading()) return;
    const failed = state.error() !== undefined;
    if (!failed && !state.hasValue()) return;
    const pending = failed ? wasPending : state.value()?.pending === true;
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

  return {
    pending: computed(() => state.hasValue() && state.value().pending),
    expect: () => {
      wasPending = true;
    },
  };
}
