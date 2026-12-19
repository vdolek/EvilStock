import { Component, computed, inject, input } from '@angular/core';
import type { TaxRewardItem } from '../../api/generated/model';
import { platformNames } from '../../investments/names';
import { Badge } from '../../ui/badge/badge';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { formatMoney } from '../../ui/format';
import { LimitMeter } from '../../ui/limit-meter/limit-meter';
import { amountScale, scaled } from '../../ui/private/amount-scale';
import { Private } from '../../ui/private/private';
import { PrivateMode } from '../../ui/private/private-mode';
import { rewardTexts } from './tax-texts';

/** The crypto rewards of the year as § 10 income, each kind with its own limit. */
@Component({
  selector: 'app-tax-rewards',
  imports: [Badge, Card, DataList, LimitMeter, Private],
  templateUrl: './tax-rewards.html',
  styleUrl: './tax-rewards.css',
})
export class TaxRewards {
  readonly rewards = input.required<readonly TaxRewardItem[]>();

  private readonly privateMode = inject(PrivateMode);

  /**
   * The rows with their state: none while the amounts are blurred, else whether the limit exempted them judged from
   * the amount as it shows.
   */
  protected readonly rows = computed(() =>
    this.rewards().map((reward) => ({
      state: this.state(reward),
      ...reward,
      ...rewardTexts[reward.kind],
      key: `${reward.kind} ${reward.platforms.join()}`,
      where: `${reward.platforms.map((platform) => platformNames[platform]).join(', ')} · ${String(reward.count)} připsání`,
    })),
  );

  protected readonly formatMoney = formatMoney;

  private state(reward: TaxRewardItem): 'hidden' | 'exempt' | 'taxable' {
    if (this.privateMode.mode() === 'blur') return 'hidden';
    const exempt = amountScale() === 1 ? reward.exempt : scaled(reward.income) <= reward.limit;
    return exempt ? 'exempt' : 'taxable';
  }
}
