import { Component, computed, input, output } from '@angular/core';
import type { UnpairedTransferItem } from '../../api/generated/model';
import { TransactionKind } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Icon } from '../../ui/icon/icon';
import { formatCount, formatDate, formatDateTime, formatDay, plural } from '../../ui/format';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import type { Upload } from './portu-upload';

@Component({
  selector: 'app-upload-result',
  imports: [Alert, Button, Card, Icon, StatTile],
  templateUrl: './upload-result.html',
  styleUrl: './upload-result.css',
})
export class UploadResult {
  readonly upload = input.required<Upload>();
  readonly uploadAnother = output();

  protected readonly saved = computed(() => {
    const upload = this.upload();
    return upload.kind === 'saved' ? upload : undefined;
  });

  protected readonly rejected = computed(() => {
    const upload = this.upload();
    return upload.kind === 'rejected' ? upload.reason : undefined;
  });

  protected readonly withoutPriceSource = computed(() => {
    const symbols = this.saved()?.item.newAssetsWithoutPriceSource ?? [];
    if (symbols.length === 0) return undefined;
    if (symbols.length === 1)
      return `Fond ${symbols.join('')} nemá zdroj ceny. Oceňuje se cenou vlastních nákupů a prodejů.`;
    const listed = `${symbols.slice(0, -1).join(', ')} a ${symbols.at(-1) ?? ''}`;
    return `Fondy ${listed} nemají zdroj ceny. Oceňují se cenou vlastních nákupů a prodejů.`;
  });

  protected readonly formatCount = formatCount;
  protected readonly formatDate = formatDate;
  protected readonly formatDateTime = formatDateTime;
  protected readonly plural = plural;

  protected describeTransfer(transfer: UnpairedTransferItem): string {
    const day = formatDay(transfer.day);
    const counterparty = transfer.counterparty ?? 'neznámého portfolia';
    return transfer.kind === TransactionKind.TransferOut
      ? `${day}: převod ${transfer.symbol} z ${transfer.portfolio} do ${counterparty}`
      : `${day}: příchod ${transfer.symbol} do ${transfer.portfolio} z ${counterparty}`;
  }
}
