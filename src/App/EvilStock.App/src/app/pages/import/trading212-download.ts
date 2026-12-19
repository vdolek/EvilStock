import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Trading212DownloadsService, getTrading212DownloadStateResource } from '../../api/generated';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Icon } from '../../ui/icon/icon';
import { formatCount, formatDateTime, formatTime, plural } from '../../ui/format';
import { Spinner } from '../../ui/spinner/spinner';
import { followPendingDownload } from './pending-download';
import { outcomeLabel, runNote, sourceLabel } from './run-labels';
import type { ImportRunItem } from '../../api/generated/model';
import { ShownNames } from '../../investments/names';
import { freshRead } from '../../cache/api-cache';
import { RunNote } from './run-note';

type RequestOutcome = 'not-configured' | 'failed';

interface RequestedDownload {
  lastRunId: string | undefined;
  at: number;
}

/** How long a requested download may take to start; another instance holding the lock drops the request. */
const awaitMilliseconds = 3 * 60_000;

@Component({
  selector: 'app-trading212-download',
  providers: [ShownNames],
  imports: [Alert, Badge, Button, Card, Icon, RouterLink, RunNote, Spinner],
  templateUrl: './trading212-download.html',
  styleUrl: './trading212-download.css',
})
export class Trading212Download {
  private readonly downloads = inject(Trading212DownloadsService);

  /** After every download that ended. */
  readonly downloaded = output();

  protected readonly state = getTrading212DownloadStateResource({ context: freshRead() });
  private readonly names = inject(ShownNames);
  protected readonly requesting = signal(false);
  protected readonly outcome = signal<RequestOutcome | undefined>(undefined);
  /** A requested download not yet seen to end: until a newer run, as any instance may take it. */
  private readonly requested = signal<RequestedDownload | undefined>(undefined);
  private readonly follow = followPendingDownload(
    this.state,
    (value) => value.running || this.awaiting(value.lastRun?.id),
    () => {
      this.requested.set(undefined);
      this.downloaded.emit();
    },
  );
  protected readonly running = this.follow.pending;

  protected readonly outcomeLabel = outcomeLabel;
  protected readonly runNote = runNote;
  protected readonly formatDateTime = formatDateTime;
  protected readonly formatTime = formatTime;

  /** Reads the state again after another card changed the account. */
  reload(): void {
    this.state.reload();
  }

  /** Whether the next scheduled download is due already; the worker checks every minute. */
  protected due(next: string): boolean {
    return new Date(next).getTime() <= Date.now();
  }

  protected newTransactions(count: number): string {
    return `${formatCount(count)} ${plural(count, 'nová transakce', 'nové transakce', 'nových transakcí')}`;
  }

  private awaiting(lastRunId: string | undefined): boolean {
    const requested = this.requested();
    return (
      requested !== undefined && requested.lastRunId === lastRunId && Date.now() - requested.at < awaitMilliseconds
    );
  }

  protected async download(): Promise<void> {
    this.requesting.set(true);
    this.outcome.set(undefined);
    const lastRunId = this.state.hasValue() ? this.state.value().lastRun?.id : undefined;
    try {
      await firstValueFrom(this.downloads.createTrading212Download());
      this.requested.set({ lastRunId, at: Date.now() });
      this.follow.expect();
      this.state.reload();
    } catch (error) {
      const notConfigured = error instanceof HttpErrorResponse && error.status === 409;
      this.outcome.set(notConfigured ? 'not-configured' : 'failed');
      if (notConfigured) this.state.reload();
    } finally {
      this.requesting.set(false);
    }
  }

  protected sourceLabel(run: ImportRunItem): string {
    return sourceLabel(run, this.names.value());
  }
}
