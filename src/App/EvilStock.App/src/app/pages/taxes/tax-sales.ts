import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { TaxSaleItem, TaxSaleLotItem, TaxSaleStatus, TaxSectionItem } from '../../api/generated/model';
import { Badge } from '../../ui/badge/badge';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatDay, formatMoney, formatSignedMoney, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { Quantity } from '../../ui/quantity/quantity';
import { Trend } from '../../ui/trend/trend';
import { formatHeld, formatHeldRange, statusBadges } from './tax-texts';

/** The sales of one section with their FIFO lots, each sale opening onto the lots it took, and the section's totals. */
@Component({
  selector: 'app-tax-sales',
  imports: [Badge, Card, DataList, EmptyState, Icon, Private, Quantity, RouterLink, Trend],
  templateUrl: './tax-sales.html',
  styleUrl: './tax-sales.css',
})
export class TaxSales {
  readonly section = input.required<TaxSectionItem>();
  readonly year = input.required<number>();

  protected readonly crypto = computed(() => this.section().category === 'Crypto');
  protected readonly heading = computed(() =>
    this.crypto() ? 'Prodeje a směny kryptoaktiv' : 'Prodeje cenných papírů',
  );
  protected readonly subtitle = computed(() => {
    const count = this.section().sales.length;
    const sales = `${String(count)} ${plural(count, 'prodej', 'prodeje', 'prodejů')}`;
    return this.crypto()
      ? `${sales} · směna za jiné kryptoaktivum je prodej za hodnotu získaného`
      : `${sales} · párování FIFO po účtech`;
  });
  protected readonly open = signal<ReadonlySet<string>>(new Set());

  protected readonly statusBadges = statusBadges;
  protected readonly formatDay = formatDay;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatHeld = formatHeld;
  protected readonly formatHeldRange = formatHeldRange;

  /** A lot of a sale the limit exempted is exempt by the limit; otherwise by its holding test. */
  protected lotStatus(sale: TaxSaleItem, lot: TaxSaleLotItem): TaxSaleStatus {
    if (sale.status === 'ExemptLimit') return 'ExemptLimit';
    return lot.exempt ? 'ExemptTest' : 'Taxable';
  }

  protected toggle(sale: TaxSaleItem): void {
    this.open.update((open) => {
      const next = new Set(open);
      if (!next.delete(sale.transactionId)) next.add(sale.transactionId);
      return next;
    });
  }
}
