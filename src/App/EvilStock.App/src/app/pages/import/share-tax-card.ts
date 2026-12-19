import { Component, computed, inject, input, signal } from '@angular/core';
import { listShareTaxYearsResource } from '../../api/generated';
import type { ShareTaxYearItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatMoney, formatTaxRate } from '../../ui/format';
import { Private } from '../../ui/private/private';
import { PrivateMode } from '../../ui/private/private-mode';
import { methodNames } from './share-tax';
import { ShareTaxDialog } from './share-tax-dialog';

/** How the grants of an employee shares account are taxed, year by year. */
@Component({
  selector: 'app-share-tax-card',
  imports: [Alert, Badge, Button, Card, DataList, EmptyState, Private, ShareTaxDialog, Tooltip],
  templateUrl: './share-tax-card.html',
  styleUrl: './share-tax-card.css',
})
export class ShareTaxCard {
  protected readonly privateMode = inject(PrivateMode);

  readonly accountId = input.required<string>();
  readonly accountName = input.required<string>();

  protected readonly years = listShareTaxYearsResource(computed(() => this.accountId()));
  protected readonly editing = signal(false);
  /** The year the dialog edits; none when it adds one. */
  protected readonly edited = signal<ShareTaxYearItem | undefined>(undefined);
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
