import { freshRead } from '../../cache/api-cache';
import { Component, computed, effect, inject, input, linkedSignal, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ImportRunsService, listImportRunsResource, previewImportRunDeleteResource } from '../../api/generated';
import type { DataSource, ImportRunItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { Dialog } from '../../ui/dialog/dialog';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatDateTime, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import type { IconName } from '../../ui/icon/icons';
import { keptPage } from '../../ui/pager/kept-page';
import { PagedList } from '../../ui/pager/paged-list';
import { Spinner } from '../../ui/spinner/spinner';
import { Switch } from '../../ui/switch/switch';
import { isUpload, outcomeLabel, runNote, sourceLabel } from './run-labels';
import { RunNote } from './run-note';
import { ShownNames } from '../../investments/names';

interface Removed {
  icon: IconName;
  text: string;
  warning?: boolean;
}

/**
 * The runs of the page's sources by pages, newest first; a source that downloads on its own hides its downloads that
 * added nothing. The latest run of an account that added transactions can be deleted after a confirmation in a modal
 * that counts what goes.
 */
@Component({
  selector: 'app-run-history',
  providers: [ShownNames],
  imports: [
    Alert,
    Badge,
    Button,
    Card,
    DataList,
    Dialog,
    EmptyState,
    Icon,
    PagedList,
    RunNote,
    Spinner,
    Switch,
    Tooltip,
  ],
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
  protected readonly result = keptPage(this.allRuns);
  protected readonly runs = computed(() => this.result()?.items);
  protected readonly loading = this.allRuns.isLoading;
  protected readonly loadFailed = computed(() => this.allRuns.error() !== undefined);

  /** The run whose delete waits for a confirmation. */
  protected readonly confirming = signal<ImportRunItem | undefined>(undefined);
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);
  private readonly preview = previewImportRunDeleteResource(
    computed(() => this.confirming()?.id),
    { context: freshRead() },
  );
  protected readonly previewFailed = computed(() => this.preview.error() !== undefined);
  protected readonly upload = computed(() => {
    const run = this.confirming();
    return run !== undefined && isUpload(run);
  });
  /** What the delete takes back, once counted. */
  protected readonly removed = computed<Removed[] | undefined>(() => {
    if (!this.preview.hasValue()) return undefined;
    const counts = this.preview.value();
    const removed: Removed[] = [
      {
        icon: 'list',
        text: `${formatCount(counts.transactions)} ${plural(counts.transactions, 'transakce', 'transakce', 'transakcí')}`,
      },
    ];
    if (counts.emptyPortfolios > 0)
      removed.push({
        icon: 'folder',
        text: `${formatCount(counts.emptyPortfolios)} ${plural(counts.emptyPortfolios, 'portfolio, které tím zůstane prázdné', 'portfolia, která tím zůstanou prázdná', 'portfolií, která tím zůstanou prázdná')}`,
      });
    if (counts.unpairedTransfers > 0)
      removed.push({
        icon: 'arrows-exchange',
        text: `${formatCount(counts.unpairedTransfers)} ${plural(counts.unpairedTransfers, 'spárovaný přesun se rozpojí', 'spárované přesuny se rozpojí', 'spárovaných přesunů se rozpojí')}`,
        warning: true,
      });
    if (counts.purchases > 0)
      removed.push({
        icon: 'coins',
        text: `${formatCount(counts.purchases)} ${plural(counts.purchases, 'nákup', 'nákupy', 'nákupů')} z AnyCoinu bez příchodu`,
        warning: true,
      });
    return removed;
  });

  private readonly importRuns = inject(ImportRunsService);

  protected readonly outcomeLabel = outcomeLabel;
  private readonly names = inject(ShownNames);

  protected sourceLabel(run: ImportRunItem): string {
    return sourceLabel(run, this.names.value());
  }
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
    this.names.reload();
  }

  /** Names the runs by the accounts as they are now. */
  reloadNames(): void {
    this.names.reload();
  }

  protected confirm(run: ImportRunItem): void {
    this.deleteFailed.set(false);
    this.confirming.set(run);
  }

  protected closeDialog(open: boolean): void {
    if (!open) this.confirming.set(undefined);
  }

  protected async deleteRun(run: ImportRunItem): Promise<void> {
    this.deleting.set(true);
    this.deleteFailed.set(false);
    try {
      await firstValueFrom(this.importRuns.deleteImportRun(run.id));
    } catch {
      this.deleteFailed.set(true);
      return;
    } finally {
      this.deleting.set(false);
    }
    if (this.confirming() === run) this.confirming.set(undefined);
    this.allRuns.reload();
    this.deleted.emit();
  }
}
