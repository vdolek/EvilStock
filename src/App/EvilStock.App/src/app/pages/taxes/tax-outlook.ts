import { Component, computed, input, linkedSignal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { TaxOutlookItem } from '../../api/generated/model';
import { daysBetween } from '../../investments/period';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { pragueDay } from '../../ui/calendar/day';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatDay, formatMoney, formatSignedMoney, plural } from '../../ui/format';
import { Private } from '../../ui/private/private';
import { Quantity } from '../../ui/quantity/quantity';
import { Trend } from '../../ui/trend/trend';

/** What is left of each limit this year and the lots that pass the time test within three months. */
@Component({
  selector: 'app-tax-outlook',
  imports: [Button, Card, DataList, EmptyState, Private, Quantity, RouterLink, Trend],
  templateUrl: './tax-outlook.html',
  styleUrl: './tax-outlook.css',
})
export class TaxOutlook {
  readonly outlook = input.required<TaxOutlookItem>();

  protected readonly firstLots = 10;
  protected readonly allShown = linkedSignal({ source: this.outlook, computation: () => false });
  protected readonly lots = computed(() => {
    const lots = this.outlook().lots;
    return this.allShown() ? lots : lots.slice(0, this.firstLots);
  });

  protected readonly limits = computed(() => {
    const outlook = this.outlook();
    const limits: { label: string; left: number }[] = [];
    if (typeof outlook.securitiesLeft === 'number')
      limits.push({ label: 'Cenné papíry letos do limitu', left: outlook.securitiesLeft });
    if (typeof outlook.cryptoLeft === 'number')
      limits.push({ label: 'Kryptoaktiva letos do limitu', left: outlook.cryptoLeft });
    return limits;
  });

  protected readonly formatCount = formatCount;
  protected readonly formatDay = formatDay;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;

  /** How many days are left until the day, from today in Prague. */
  protected until(day: string): string {
    const days = Math.max(0, Math.round(daysBetween(pragueDay(new Date()), day)));
    return `za ${String(days)} ${plural(days, 'den', 'dny', 'dní')}`;
  }
}
