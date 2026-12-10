import { Component, computed, input, output } from '@angular/core';
import type { UnpairedTransferItem } from '../../api/generated/model';
import { Platform, TransactionKind } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Icon } from '../../ui/icon/icon';
import { formatCount, formatDate, formatDateTime, formatDay, plural } from '../../ui/format';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import type { Upload } from './account-upload';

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

  /** The Portu upload, which brings portfolios and transfers. */
  protected readonly portu = computed(() => {
    const saved = this.saved();
    return saved?.source === Platform.Portu ? saved.item : undefined;
  });

  /** The new transactions of a Portu upload, the new rows of a Revolut one, and the known ones. */
  protected readonly counts = computed(() => {
    const saved = this.saved();
    if (saved === undefined) return undefined;
    return saved.source === Platform.Portu
      ? { label: 'Nové transakce', added: saved.item.newTransactions, known: saved.item.knownTransactions }
      : { label: 'Nové řádky', added: saved.item.newRows, known: saved.item.knownRows };
  });

  protected readonly withoutPriceSource = computed(() => {
    const saved = this.saved();
    const symbols = saved?.item.newAssetsWithoutPriceSource ?? [];
    if (saved === undefined || symbols.length === 0) return undefined;
    const [one, many] = saved.source === Platform.Portu ? ['Fond', 'Fondy'] : ['Mince', 'Mince'];
    if (symbols.length === 1)
      return `${one} ${symbols.join('')} nemá zdroj ceny. Oceňuje se cenou vlastních nákupů a prodejů.`;
    const listed = `${symbols.slice(0, -1).join(', ')} a ${symbols.at(-1) ?? ''}`;
    return `${many} ${listed} nemají zdroj ceny. Oceňují se cenou vlastních nákupů a prodejů.`;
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
