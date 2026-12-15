import { Component, computed, inject, input, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ImportRunsService, listImportRunsResource } from '../../api/generated';
import type { DataSource } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatDateTime } from '../../ui/format';
import { outcomeLabel, runNote, sourceLabel } from './run-labels';

/** The latest runs of the page's sources; the latest upload of an account can be deleted after a confirmation. */
@Component({
  selector: 'app-run-history',
  imports: [Alert, Badge, Button, Card, DataList, EmptyState],
  templateUrl: './run-history.html',
  styleUrl: './run-history.css',
})
export class RunHistory {
  readonly sources = input.required<readonly DataSource[]>();

  /** After a deleted run, as the assets may have changed. */
  readonly deleted = output();

  // The server lists the latest runs of all sources; paging per source is deferred.
  private readonly allRuns = listImportRunsResource();
  protected readonly runs = computed(() =>
    this.allRuns.hasValue() ? this.allRuns.value().filter((run) => this.sources().includes(run.source)) : undefined,
  );
  protected readonly loading = this.allRuns.isLoading;
  protected readonly loadFailed = computed(() => this.allRuns.error() !== undefined);

  /** The run whose delete waits for a confirmation. */
  protected readonly confirming = signal<string | undefined>(undefined);
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);

  private readonly importRuns = inject(ImportRunsService);

  protected readonly outcomeLabel = outcomeLabel;
  protected readonly sourceLabel = sourceLabel;
  protected readonly runNote = runNote;
  protected readonly formatCount = formatCount;
  protected readonly formatDateTime = formatDateTime;

  reload(): void {
    this.deleteFailed.set(false);
    this.allRuns.reload();
  }

  protected confirm(id: string): void {
    this.deleteFailed.set(false);
    this.confirming.set(id);
  }

  protected async deleteRun(id: string): Promise<void> {
    this.deleting.set(true);
    try {
      await firstValueFrom(this.importRuns.deleteImportRun(id));
    } catch {
      this.deleteFailed.set(true);
    } finally {
      this.deleting.set(false);
      if (this.confirming() === id) this.confirming.set(undefined);
    }
    this.allRuns.reload();
    this.deleted.emit();
  }
}
