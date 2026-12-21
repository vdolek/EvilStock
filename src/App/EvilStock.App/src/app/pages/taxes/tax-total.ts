import { Component, computed, inject, input } from '@angular/core';
import type { TaxReportItem } from '../../api/generated/model';
import { formatMoney, formatTaxRate } from '../../ui/format';
import { Help } from '../../ui/help/help';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { PrivateMode } from '../../ui/private/private-mode';

/** One part of the year's tax: its base, the rate it is taxed at and the tax, with the credit where there is one. */
interface TaxPart {
  key: string;
  name: string;
  law: string;
  base: number;
  rate: string;
  tax: number;
  credit?: number;
  note?: string;
}

/** The gap between two segments of the bar, in hundredths of its width. */
const barGap = 0.6;

export const taxTotalHelp =
  'Součet daně ze všech částí roku podle zvoleného kurzu a sazby. U zaměstnaneckých akcií je v něm i sociální a zdravotní pojistné. Slevy na dani, zálohy a daň z ostatních příjmů aplikace nezná.';

/** The tax of the year in one sum, and the base, rate and tax of each part it comes from. */
@Component({
  selector: 'app-tax-total',
  imports: [Help, Icon, Private],
  templateUrl: './tax-total.html',
  styleUrl: './tax-total.css',
})
export class TaxTotal {
  readonly report = input.required<TaxReportItem>();
  readonly comparison = input('');

  private readonly privateMode = inject(PrivateMode);

  protected readonly help = taxTotalHelp;
  protected readonly formatMoney = formatMoney;

  protected readonly parts = computed<TaxPart[]>(() => {
    const report = this.report();
    const rate = `${String(report.taxRate)}\u00a0%`;
    const rewards = report.rewards.reduce(
      (sum, row) => ({ base: sum.base + row.taxableIncome, tax: sum.tax + row.tax }),
      { base: 0, tax: 0 },
    );
    const parts: TaxPart[] = [
      {
        key: 'securities',
        name: 'Cenné papíry',
        law: '§ 10',
        base: report.securities.base,
        rate,
        tax: report.securities.tax,
      },
      {
        key: 'crypto',
        name: 'Kryptoaktiva',
        law: '§ 10',
        base: report.crypto.base,
        rate,
        tax: report.crypto.tax,
      },
    ];
    if (report.rewards.length > 0) {
      parts.push({
        key: 'rewards',
        name: 'Odměny kryptoaktiv',
        law: '§ 10',
        base: rewards.base,
        rate,
        tax: rewards.tax,
      });
    }
    parts.push(
      {
        key: 'foreign',
        name: 'Dividendy a úroky',
        law: '§ 8 · samostatný základ',
        base: report.foreign.separateBase,
        rate: '15\u00a0%',
        tax: report.foreign.toPay,
        credit: report.foreign.credit,
      },
      {
        key: 'shares',
        name: 'Zaměstnanecké akcie',
        law: '§ 7 · daň a pojistné',
        base: report.shares.income,
        rate: report.shares.income > 0 ? formatTaxRate(report.shares.tax / report.shares.income) : '–',
        tax: report.shares.tax,
      },
    );
    return parts;
  });

  /** Each part's segment of the bar in hundredths of its width; no tax, no segment, and blurred there is no bar. */
  protected readonly segments = computed(() => {
    const total = this.report().estimate;
    if (total <= 0 || this.privateMode.mode() === 'blur') return [];
    const parts = this.parts().filter((part) => part.tax > 0);
    const room = 100 - barGap * (parts.length - 1);
    let x = 0;
    return parts.map((part) => {
      const width = (room * part.tax) / total;
      const segment = { key: part.key, x, width };
      x += width + barGap;
      return segment;
    });
  });
}
