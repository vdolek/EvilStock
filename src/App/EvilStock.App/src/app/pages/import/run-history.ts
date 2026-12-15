import { Component, computed, effect, inject, input, linkedSignal, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ImportRunsService, listImportRunsResource } from '../../api/generated';
import type { DataSource, ImportRunPageItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatDateTime } from '../../ui/format';
import { Pager } from '../../ui/pager/pager';
import { Switch } from '../../ui/switch/switch';
import { outcomeLabel, runNote, sourceLabel } from './run-labels';

/**
 * The runs of the page's sources by pages, newest first; a source that downloads on its own hides its downloads that
 * added nothing. The latest upload of an account can be deleted after a confirmation.
 */
@Component({
  selector: 'app-run-history',
  imports: [Alert, Badge, Button, Card, DataList, EmptyState, Pager, Switch],
  templateUrl: './run-history.html',
  styleUrl: './run-history.css',
})
export class RunHistory {
  readonly sources = input.required<readonly DataSource[]>();
  /** The sources download on their own: the downloads that added nothing start hidden. */
  readonly automatic = input(false);

  /** After a deleted run, as the assets may have changed. */
  readonly deleted = output();

  protected readonly hideUnchanged = linkedSignal(() => this.automatic());
  protected readonly pageSize = signal(20);
  /** Back to the first page whenever the list changes its rows. */
  protected readonly page = linkedSignal({
    source: () => ({ hide: this.hideUnchanged(), size: this.pageSize(), sources: this.sources() }),
    computation: () => 1,
  });
  private readonly allRuns = listImportRunsResource(
    computed(() => ({
      source: [...this.sources()],
      hideUnchanged: this.hideUnchanged(),
      page: this.page(),
      pageSize: this.pageSize(),
    })),
  );
  /** The last page while the next one loads. */
  protected readonly result = linkedSignal<
    { value?: ImportRunPageItem; loading: boolean },
    ImportRunPageItem | undefined
  >({
    source: () => ({
      value: this.allRuns.hasValue() ? this.allRuns.value() : undefined,
      loading: this.allRuns.isLoading(),
    }),
    computation: (source, previous) => source.value ?? (source.loading ? previous?.value : undefined),
  });
  protected readonly runs = computed(() => this.result()?.items);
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

  constructor() {
    // A page emptied by a delete or by new runs moves to the last page that has rows.
    effect(() => {
      const result = this.result();
      if (result?.items.length === 0 && result.total > 0) this.page.set(Math.ceil(result.total / this.pageSize()));
    });
  }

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
