import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { listShareTaxYearsResource, ShareTaxYearsService } from '../../api/generated';
import type { ShareTaxYearItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { Dialog } from '../../ui/dialog/dialog';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatMoney, formatTaxRate } from '../../ui/format';
import { Private } from '../../ui/private/private';
import { PrivateMode } from '../../ui/private/private-mode';
import { methodNames } from './share-tax';
import { ShareTaxDialog } from './share-tax-dialog';

/** How the grants of an employee shares account are taxed, year by year. */
@Component({
  selector: 'app-share-tax-card',
  imports: [Alert, Badge, Button, Card, DataList, Dialog, EmptyState, Private, ShareTaxDialog, Tooltip],
  templateUrl: './share-tax-card.html',
  styleUrl: './share-tax-card.css',
})
export class ShareTaxCard {
  private readonly taxYears = inject(ShareTaxYearsService);
  protected readonly privateMode = inject(PrivateMode);

  readonly accountId = input.required<string>();
  readonly accountName = input.required<string>();

  protected readonly years = listShareTaxYearsResource(computed(() => this.accountId()));
  protected readonly editing = signal(false);
  /** The year the dialog edits; none when it adds one. */
  protected readonly edited = signal<ShareTaxYearItem | undefined>(undefined);
  /** The year whose deletion waits for a confirmation. */
  protected readonly confirming = signal<ShareTaxYearItem | undefined>(undefined);
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);
  /** The years with a grant that has no price or no rate, so their income leaves it out. */
  protected readonly incompleteYears = computed(() =>
    this.years.hasValue()
      ? this.years
          .value()
          .years.filter((year) => year.incomplete)
          .map((year) => year.year)
          .join(', ')
      : '',
  );
  protected readonly takenYears = computed(() =>
    this.years.hasValue()
      ? this.years
          .value()
          .years.filter((year) => year.setting)
          .map((year) => year.year)
      : [],
  );

  /** After the account's grants changed. */
  reload(): void {
    this.years.reload();
  }

  protected edit(year: ShareTaxYearItem | undefined): void {
    this.edited.set(year);
    this.editing.set(true);
  }

  protected confirm(year: ShareTaxYearItem): void {
    this.deleteFailed.set(false);
    this.confirming.set(year);
  }

  protected closeDelete(open: boolean): void {
    if (!open && !this.deleting()) this.confirming.set(undefined);
  }

  protected async deleteYear(year: ShareTaxYearItem): Promise<void> {
    if (this.deleting()) return;
    this.deleting.set(true);
    this.deleteFailed.set(false);
    try {
      await firstValueFrom(this.taxYears.deleteShareTaxYear(this.accountId(), year.year));
    } catch (error) {
      // A year that is already gone is what the delete asked for.
      if (!(error instanceof HttpErrorResponse && error.status === 404)) {
        this.deleteFailed.set(true);
        return;
      }
    } finally {
      this.deleting.set(false);
    }
    this.confirming.set(undefined);
    this.years.reload();
  }

  protected method(year: ShareTaxYearItem): string {
    return year.setting ? methodNames[year.setting.method] : '';
  }

  protected rate(year: ShareTaxYearItem): string {
    return year.marginal === null || year.marginal === undefined ? '—' : formatTaxRate(year.marginal);
  }

  protected money(value: number | null | undefined): string {
    return value === null || value === undefined ? '—' : formatMoney(value);
  }
}
