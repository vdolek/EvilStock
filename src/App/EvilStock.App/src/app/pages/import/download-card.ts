import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { ImportRunItem } from '../../api/generated/model';
import { ShownNames } from '../../investments/names';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Icon } from '../../ui/icon/icon';
import type { IconName } from '../../ui/icon/icons';
import { formatCount, formatDateTime, formatTime, plural } from '../../ui/format';
import { Spinner } from '../../ui/spinner/spinner';
import { DownloadSource } from './download-source';
import { followPendingDownload } from './pending-download';
import { outcomeLabel, runNote, sourceLabel } from './run-labels';
import { RunNote } from './run-note';

type RequestOutcome = 'refused' | 'failed';

interface RequestedDownload {
  lastRunId: string | undefined;
  at: number;
}

/** How long a requested download may take to start; another instance holding the lock drops the request. */
const awaitMilliseconds = 3 * 60_000;

/**
 * The last run, the next one and a button to download now of the download its `DownloadSource` provides. Projects
 * `[blocked]` while the download lacks what it needs, `[details]` under the last run and `[refused]` when a request
 * is refused for it.
 */
@Component({
  selector: 'app-download-card',
  providers: [ShownNames],
  imports: [Alert, Badge, Button, Card, Icon, RunNote, Spinner],
  templateUrl: './download-card.html',
  styleUrl: './download-card.css',
})
export class DownloadCard {
  private readonly source = inject(DownloadSource);
  private readonly names = inject(ShownNames);

  readonly heading = input.required<string>();
  readonly icon = input.required<IconName>();
  readonly subtitle = input.required<string>();
  /** The source in the genitive: „Stav … se nepodařilo načíst“. */
  readonly of = input.required<string>();
  /** What runs: „Stahuji …“. */
  readonly runningText = input.required<string>();

  /** After every download that ended. */
  readonly downloaded = output();

  protected readonly state = this.source.state;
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

  protected ready(): boolean {
    return this.state.hasValue() && this.source.ready(this.state.value());
  }

  /** Whether the next scheduled download is due already; the worker checks every minute. */
  protected due(next: string): boolean {
    return new Date(next).getTime() <= Date.now();
  }

  protected newTransactions(count: number): string {
    return `${formatCount(count)} ${plural(count, 'nová transakce', 'nové transakce', 'nových transakcí')}`;
  }

  protected sourceLabel(run: ImportRunItem): string {
    return sourceLabel(run, this.names.value());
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
      await firstValueFrom(this.source.request());
      this.requested.set({ lastRunId, at: Date.now() });
      this.follow.expect();
      this.state.reload();
    } catch (error) {
      const refused = error instanceof HttpErrorResponse && error.status === 409;
      this.outcome.set(refused ? 'refused' : 'failed');
      if (refused) this.state.reload();
    } finally {
      this.requesting.set(false);
    }
  }
}
