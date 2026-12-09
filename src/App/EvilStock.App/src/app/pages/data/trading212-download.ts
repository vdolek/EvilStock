import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Trading212DownloadsService, getTrading212DownloadStateResource } from '../../api/generated';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Icon } from '../../ui/icon/icon';
import { formatCount, formatDateTime, formatTime, plural } from '../../ui/format';
import { followPendingDownload } from './pending-download';
import { outcomeLabel, runNote } from './run-labels';

type RequestOutcome = 'not-configured' | 'failed';

@Component({
  selector: 'app-trading212-download',
  imports: [Alert, Badge, Button, Card, Icon],
  templateUrl: './trading212-download.html',
  styleUrl: './trading212-download.css',
})
export class Trading212Download {
  private readonly downloads = inject(Trading212DownloadsService);

  /** After every download that ended. */
  readonly downloaded = output();

  protected readonly state = getTrading212DownloadStateResource();
  protected readonly requesting = signal(false);
  protected readonly outcome = signal<RequestOutcome | undefined>(undefined);
  private readonly follow = followPendingDownload(
    this.state,
    (value) => value.running,
    () => {
      this.downloaded.emit();
    },
  );
  protected readonly running = this.follow.pending;

  protected readonly subtitle = computed(() => {
    const name = this.state.hasValue() ? this.state.value().lastRun?.accountName : undefined;
    return name ? `Účet ${name}` : undefined;
  });

  protected readonly outcomeLabel = outcomeLabel;
  protected readonly runNote = runNote;
  protected readonly formatDateTime = formatDateTime;
  protected readonly formatTime = formatTime;

  /** Whether the next scheduled download is due already; the worker checks every minute. */
  protected due(next: string): boolean {
    return new Date(next).getTime() <= Date.now();
  }

  protected newTransactions(count: number): string {
    return `${formatCount(count)} ${plural(count, 'nová transakce', 'nové transakce', 'nových transakcí')}`;
  }

  protected async download(): Promise<void> {
    this.requesting.set(true);
    this.outcome.set(undefined);
    try {
      await firstValueFrom(this.downloads.createTrading212Download());
      this.follow.expect();
      this.state.reload();
    } catch (error) {
      this.outcome.set(error instanceof HttpErrorResponse && error.status === 409 ? 'not-configured' : 'failed');
    } finally {
      this.requesting.set(false);
    }
  }
}
