import { Component, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ImportRunsService, listImportRunsResource } from '../../api/generated';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatDateTime } from '../../ui/format';
import { PageHeader } from '../../ui/page-header/page-header';
import { AccountUpload } from './account-upload';
import { EmployeeShares } from './employee-shares';
import { PriceSources } from './price-sources';
import { outcomeLabel, runNote, sourceLabel } from './run-labels';
import { Trading212Download } from './trading212-download';
import { WalletDownload } from './wallet-download';

@Component({
  selector: 'app-data',
  imports: [
    AccountUpload,
    Alert,
    Badge,
    Button,
    Card,
    DataList,
    EmployeeShares,
    EmptyState,
    PageHeader,
    PriceSources,
    Trading212Download,
    WalletDownload,
  ],
  templateUrl: './data.html',
  styleUrl: './data.css',
})
export class Data {
  protected readonly runs = listImportRunsResource();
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

  protected confirm(id: string): void {
    this.deleteFailed.set(false);
    this.confirming.set(id);
  }

  protected async deleteRun(id: string, prices: PriceSources): Promise<void> {
    this.deleting.set(true);
    try {
      await firstValueFrom(this.importRuns.deleteImportRun(id));
    } catch {
      this.deleteFailed.set(true);
    } finally {
      this.deleting.set(false);
      if (this.confirming() === id) this.confirming.set(undefined);
    }
    this.runs.reload();
    prices.reload();
  }

  protected reloadRuns(): void {
    this.deleteFailed.set(false);
    this.runs.reload();
  }
}
