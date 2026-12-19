import { Component, computed, inject, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { PriceDownloadsService, getPriceDownloadStateResource } from '../../api/generated';
import type { PriceSourceStateItem } from '../../api/generated/model';
import { DataSource } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Icon } from '../../ui/icon/icon';
import { formatCount, formatDateTime, formatTime, plural } from '../../ui/format';
import { Spinner } from '../../ui/spinner/spinner';
import {
  type PriceDownloadOutcome,
  isPriceDownloadLimit,
  priceDownloadLimitNote,
} from '../../investments/price-download';
import { followPendingDownload } from './pending-download';
import { outcomeLabel, runNote } from './run-labels';
import { freshRead } from '../../cache/api-cache';
import { RunNote } from './run-note';

@Component({
  selector: 'app-price-sources',
  imports: [Alert, Badge, Button, Card, Icon, RunNote, Spinner],
  templateUrl: './price-sources.html',
  styleUrl: './price-sources.css',
})
export class PriceSources {
  private readonly downloads = inject(PriceDownloadsService);

  /** After every download that reached the server. */
  readonly downloaded = output();

  protected readonly state = getPriceDownloadStateResource({ context: freshRead() });
  protected readonly downloading = signal(false);
  protected readonly limitNote = priceDownloadLimitNote;
  protected readonly outcome = signal<PriceDownloadOutcome | undefined>(undefined);
  private readonly follow = followPendingDownload(
    this.state,
    (value) => value.pending,
    () => {
      this.downloaded.emit();
    },
  );
  protected readonly pending = this.follow.pending;

  protected readonly subtitle = computed(() => {
    const minutes = this.state.hasValue() ? this.state.value().intervalMinutes : undefined;
    if (minutes === undefined) return undefined;
    if (minutes === null) return 'Stahují se jen ručně';
    if (minutes === 60) return 'Stahují se samy každou hodinu';
    return `Stahují se samy ${plural(minutes, 'každou', 'každé', 'každých')} ${formatCount(minutes)} ${plural(minutes, 'minutu', 'minuty', 'minut')}`;
  });

  protected readonly outcomeLabel = outcomeLabel;
  protected readonly runNote = runNote;
  protected readonly formatDateTime = formatDateTime;
  protected readonly formatTime = formatTime;

  /** Whether the next scheduled download is due already; the worker checks every minute. */
  protected due(next: string): boolean {
    return new Date(next).getTime() <= Date.now();
  }

  /** Loads the state again, after the assets changed. */
  reload(): void {
    this.state.reload();
  }

  protected async download(): Promise<void> {
    this.downloading.set(true);
    this.outcome.set(undefined);
    try {
      const item = await firstValueFrom(this.downloads.createPriceDownload());
      if (item.skipped) this.outcome.set('skipped');
      this.state.reload();
      this.downloaded.emit();
    } catch (error) {
      this.outcome.set(isPriceDownloadLimit(error) ? 'limited' : 'failed');
    } finally {
      this.downloading.set(false);
    }
  }

  protected sourceName(source: PriceSourceStateItem): string {
    switch (source.source) {
      case DataSource.Cnb:
        return 'ČNB';
      case DataSource.Csu:
        return 'ČSÚ';
      default:
        return 'Yahoo Finance';
    }
  }

  protected sourceScope(source: PriceSourceStateItem): string {
    const count = source.assetCount;
    const benchmarks = `${formatCount(source.benchmarkCount)} ${plural(source.benchmarkCount, 'benchmark', 'benchmarky', 'benchmarků')}`;
    switch (source.source) {
      case DataSource.Cnb:
        return `Kurzy ${formatCount(count)} ${plural(count, 'měny', 'měn', 'měn')} · ${benchmarks}`;
      case DataSource.Csu:
        return `Inflace · ${benchmarks}`;
      default:
        return `Ceny ${formatCount(count)} ${plural(count, 'aktiva', 'aktiv', 'aktiv')} · ${benchmarks}`;
    }
  }

  protected newRows(count: number): string {
    return `${formatCount(count)} ${plural(count, 'nový řádek', 'nové řádky', 'nových řádků')}`;
  }
}
