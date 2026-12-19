import { HttpErrorResponse } from '@angular/common/http';
import { type Signal, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { PriceDownloadsService, getPriceDownloadStateResource } from '../api/generated';
import { freshRead } from '../cache/api-cache';
import { followPendingDownload } from '../pages/import/pending-download';

/** How a download asked for on an investment page ended, when not by downloading. */
export type PriceDownloadOutcome = 'skipped' | 'limited' | 'failed';

/** Shown when the server refuses a price download for too many requests. */
export const priceDownloadLimitNote = 'Ceny lze stáhnout nejvýš pětkrát za 10 minut. Zkuste to později.';

/** Whether the price download itself was refused for too many requests, rather than the session refresh before it. */
export function isPriceDownloadLimit(error: unknown): boolean {
  return (
    error instanceof HttpErrorResponse && error.status === 429 && (error.url?.endsWith('/api/price-downloads') ?? false)
  );
}

/** The page's Stáhnout ceny and the download of newly imported data it waits for. */
export interface PriceDownload {
  readonly downloading: Signal<boolean>;
  readonly outcome: Signal<PriceDownloadOutcome | undefined>;
  /** A download of newly imported data runs; the page reloads once it ends. */
  readonly pending: Signal<boolean>;
  download(): Promise<void>;
}

/** Starts a download of the prices and reloads the page after it and after a download of newly imported data. */
export function priceDownload(reload: () => void): PriceDownload {
  const downloads = inject(PriceDownloadsService);
  const downloading = signal(false);
  const outcome = signal<PriceDownloadOutcome | undefined>(undefined);
  const pending = followPendingDownload(
    getPriceDownloadStateResource({ context: freshRead() }),
    (value) => value.pending,
    reload,
  ).pending;

  return {
    downloading: downloading.asReadonly(),
    outcome: outcome.asReadonly(),
    pending,
    download: async () => {
      downloading.set(true);
      outcome.set(undefined);
      try {
        const item = await firstValueFrom(downloads.createPriceDownload());
        if (item.skipped) outcome.set('skipped');
        reload();
      } catch (error) {
        outcome.set(isPriceDownloadLimit(error) ? 'limited' : 'failed');
      } finally {
        downloading.set(false);
      }
    },
  };
}
