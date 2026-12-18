import { Component, computed, inject, input, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';
import type { Mode } from '../../investments/filter';
import { Alert } from '../../ui/alert/alert';
import { Card } from '../../ui/card/card';
import { Donut, DonutSlice } from '../../ui/donut/donut';
import { formatCount, formatDay, formatMoney, formatShare, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { AllocationState } from './allocation-state';
import { PartBar } from './part-bar';
import { type Breakdown, type PartRow, otherKey } from './parts';

/** The parts of the selection's value on the last day: a donut beside the list, or the list alone with its bars. */
@Component({
  selector: 'app-breakdown-card',
  imports: [Alert, Card, Donut, Icon, NgTemplateOutlet, PartBar, Private, RouterLink],
  templateUrl: './breakdown-card.html',
  styleUrl: './breakdown-card.css',
})
export class BreakdownCard {
  readonly breakdown = input.required<Breakdown>();
  readonly total = input.required<number>();
  readonly day = input.required<string>();
  readonly tags = input(false);
  /** The selection's mode, which decides which tags the parts are. */
  readonly mode = input.required<Mode>();
  readonly assetsWithoutPrice = input<readonly string[]>([]);

  protected readonly active = inject(AllocationState).active;
  protected readonly otherKey = otherKey;
  protected readonly restShown = signal(false);

  protected readonly subtitle = computed(() => `ke dni ${formatDay(this.day())}`);
  protected readonly slices = computed<DonutSlice[]>(() =>
    this.breakdown().rows.map((row) => ({ key: row.key, value: row.value, tone: row.tone })),
  );
  protected readonly activeRow = computed(() => this.breakdown().rows.find((row) => row.key === this.active()));
  /** The longest bar is the largest part. */
  private readonly largest = computed(() =>
    Math.max(...[...this.breakdown().rows, ...this.breakdown().rest].map((row) => row.value), 0),
  );
  protected readonly overlaps = computed(() => this.tags() && this.breakdown().shareSum > 1.0005);
  protected readonly withoutPrice = computed(() => {
    const symbols = [...new Set(this.assetsWithoutPrice())];
    const count = symbols.length;
    return `${formatCount(count)} ${plural(count, 'aktivum nemá', 'aktiva nemají', 'aktiv nemá')} cenu (${symbols.join(', ')}).`;
  });

  protected readonly formatMoney = formatMoney;
  protected readonly formatShare = formatShare;

  protected bar(row: Pick<PartRow, 'value'>): number {
    const largest = this.largest();
    return largest > 0 ? row.value / largest : 0;
  }
}
