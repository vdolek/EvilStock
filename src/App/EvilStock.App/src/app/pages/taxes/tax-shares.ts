import { Component, input } from '@angular/core';
import type { TaxOutlookSharesItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Card } from '../../ui/card/card';
import { formatMoney } from '../../ui/format';
import { Private } from '../../ui/private/private';
import { Quantity } from '../../ui/quantity/quantity';
import { formatRatePercent } from '../import/share-tax';

/** An employee shares account after tax: granted this year with its tax, held today and what a sale today leaves. */
@Component({
  selector: 'app-tax-shares',
  imports: [Alert, Card, Private, Quantity],
  templateUrl: './tax-shares.html',
  styleUrl: './tax-shares.css',
})
export class TaxShares {
  readonly shares = input.required<TaxOutlookSharesItem>();
  readonly year = input.required<number>();
  readonly taxRate = input.required<number>();

  protected readonly formatMoney = formatMoney;
  protected readonly formatRatePercent = formatRatePercent;

  /** A tax as a deduction, with no sign on zero. */
  protected deduction(tax: number): number {
    return tax === 0 ? 0 : -tax;
  }
}
