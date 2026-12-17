import { Component, inject, computed, linkedSignal, signal } from '@angular/core';
import { listPairedTransfersResource } from '../../../api/generated';
import type { PairedTransferItem } from '../../../api/generated/model';
import { Alert } from '../../../ui/alert/alert';
import { Button } from '../../../ui/button/button';
import { Card } from '../../../ui/card/card';
import { DataList } from '../../../ui/data-list/data-list';
import { EmptyState } from '../../../ui/empty-state/empty-state';
import { formatCount, formatDay, formatMoney, plural } from '../../../ui/format';
import { Icon } from '../../../ui/icon/icon';
import { keptPage } from '../../../ui/pager/kept-page';
import { PagedList } from '../../../ui/pager/paged-list';
import { Private } from '../../../ui/private/private';
import { Spinner } from '../../../ui/spinner/spinner';
import { formatAmount, formatValue, nameOf, placeOf } from './transfer-words';
import { ShownNames } from '../../../investments/names';

/** The transfers the application paired by itself and the arrivals of AnyCoin purchases, by pages; read only. */
@Component({
  selector: 'app-paired-transfers',
  imports: [Alert, Button, Card, DataList, EmptyState, Icon, PagedList, Private, Spinner],
  templateUrl: './paired-transfers.html',
  styleUrl: './transfer-lists.css',
})
export class PairedTransfers {
  protected readonly pageSize = signal(20);
  protected readonly page = linkedSignal({ source: this.pageSize, computation: () => 1 });
  private readonly resource = listPairedTransfersResource(
    computed(() => ({ page: this.page(), pageSize: this.pageSize() })),
  );
  protected readonly result = keptPage(this.resource);
  readonly total = computed(() => this.result()?.total);
  protected readonly loading = this.resource.isLoading;
  protected readonly loadFailed = computed(() => this.resource.error() !== undefined);

  private readonly names = inject(ShownNames);

  protected placeOf(side: Parameters<typeof placeOf>[0]): string {
    return placeOf(side, this.names.value());
  }

  protected nameOf(side: Parameters<typeof nameOf>[0]): string {
    return nameOf(side, this.names.value());
  }
  protected readonly formatDay = formatDay;
  protected readonly formatAmount = formatAmount;
  protected readonly formatValue = formatValue;
  protected readonly formatMoney = formatMoney;

  reload(): void {
    this.resource.reload();
  }

  protected countText(total: number): string {
    return `${formatCount(total)} ${plural(total, 'přesun', 'přesuny', 'přesunů')}`;
  }

  protected fromName(transfer: PairedTransferItem): string {
    return transfer.paid == null ? this.nameOf(transfer.from) : `Nákup ${transfer.symbol}`;
  }
}
