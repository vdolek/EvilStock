import { Component, computed, input, output } from '@angular/core';
import { JournalKind, type PortuImportConfirmationItem, type PortuMissingRowItem } from '../../api/generated/model';
import { kindLooks } from '../../investments/journal';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { formatCount, formatDay, formatMoney, formatQuantity, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';

interface Row {
  day: string;
  what: string;
  amount: string;
}

/** Asks before a Portu file that lacks rows already stored for its days is imported. */
@Component({
  selector: 'app-portu-confirm',
  imports: [Alert, Button, Dialog, Icon, Private],
  templateUrl: './portu-confirm.html',
  styleUrl: './portu-confirm.css',
})
export class PortuConfirm {
  readonly confirmation = input.required<PortuImportConfirmationItem>();
  /** The account and the file, as the subtitle names them. */
  readonly subtitle = input.required<string>();
  readonly busy = input(false);
  readonly accept = output();
  readonly dismissed = output();

  protected readonly missing = computed(() => {
    const count = this.confirmation().missingRows;
    return `${formatCount(count)} ${plural(count, 'transakce', 'transakce', 'transakcí')}`;
  });
  protected readonly stored = computed(() =>
    plural(
      this.confirmation().missingRows,
      'která už je z jeho období uložená',
      'které už jsou z jeho období uložené',
      'které už jsou z jeho období uložené',
    ),
  );
  protected readonly rows = computed(() => this.confirmation().missing.map(row));
  protected readonly more = computed(() => {
    const count = this.confirmation().missingRows - this.confirmation().missing.length;
    return count > 0 ? `a ${plural(count, 'další', 'další', 'dalších')} ${formatCount(count)}` : undefined;
  });
  protected readonly formatCount = formatCount;
}

function row(item: PortuMissingRowItem): Row {
  const moved = item.kind === 'TransferIn' || item.kind === 'TransferOut';
  const label = moved ? kindLooks[JournalKind.Transfer].label : kindLooks[item.kind as JournalKind].label;
  const symbol = item.symbol ? ` ${item.symbol}` : '';
  return {
    day: formatDay(item.day),
    what: `${label}${symbol} · ${item.portfolio}`,
    amount: amount(item),
  };
}

/** The units of the fund, otherwise the cash. */
function amount(item: PortuMissingRowItem): string {
  if (item.quantity != null) return `${formatQuantity(item.quantity)} ks`;
  const value = Math.abs(item.amount ?? 0);
  return item.currency === 'CZK' ? formatMoney(value) : `${formatQuantity(value)} ${item.currency ?? ''}`;
}
