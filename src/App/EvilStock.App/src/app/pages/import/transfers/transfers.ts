import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { Badge } from '../../../ui/badge/badge';
import { formatCount, plural } from '../../../ui/format';
import { PageHeader } from '../../../ui/page-header/page-header';
import { Segmented, SegmentedOption } from '../../../ui/segmented/segmented';
import { importCrumbs } from '../crumbs';
import { SourceStatuses } from '../../../investments/source-statuses';
import { ConfirmedTransfers } from './confirmed-transfers';
import { PairedTransfers } from './paired-transfers';
import { UnpairedTransfers } from './unpaired-transfers';
import { ShownNames } from '../../../investments/names';

type TransferList = 'unpaired' | 'confirmed' | 'paired';

/** The three lists of transfers; a phone shows one of them at a time. */
@Component({
  selector: 'app-transfers',
  providers: [ShownNames],
  imports: [Badge, ConfirmedTransfers, PageHeader, PairedTransfers, Segmented, UnpairedTransfers],
  templateUrl: './transfers.html',
  styleUrl: './transfers.css',
})
export class Transfers {
  private readonly statuses = inject(SourceStatuses);
  private readonly unpaired = viewChild.required(UnpairedTransfers);
  private readonly confirmed = viewChild.required(ConfirmedTransfers);
  private readonly paired = viewChild.required(PairedTransfers);

  protected readonly crumbs = importCrumbs;
  protected readonly shown = signal<TransferList>('unpaired');
  protected readonly options = computed((): SegmentedOption<TransferList>[] => [
    { value: 'unpaired', label: labelled('Nespárované', this.unpaired().total()) },
    { value: 'confirmed', label: labelled('Ručně', this.confirmed().total()) },
    { value: 'paired', label: labelled('Automaticky', this.paired().total()) },
  ]);
  protected readonly unpairedCount = computed(() => {
    const count = this.unpaired().total() ?? 0;
    return count > 0 ? `${formatCount(count)} ${plural(count, 'nespárovaný', 'nespárované', 'nespárovaných')}` : '';
  });

  /** A decision moves a transfer between the lists and changes the count in the navigation. */
  protected reload(): void {
    this.unpaired().reload();
    this.confirmed().reload();
    this.paired().reload();
    this.statuses.reload();
  }
}

function labelled(label: string, count: number | undefined): string {
  return count === undefined ? label : `${label} · ${formatCount(count)}`;
}
