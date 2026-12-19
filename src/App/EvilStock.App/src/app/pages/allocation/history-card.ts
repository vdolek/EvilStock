import { Component, computed, inject, input } from '@angular/core';
import type { AllocationItem } from '../../api/generated/model';
import { zoomBackLabels } from '../../investments/period';
import { Selection } from '../../investments/selection';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { formatCompact, formatDay, formatMoney, formatShare } from '../../ui/format';
import { ChartSeries, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { AllocationState } from './allocation-state';
import type { Breakdown } from './parts';
import { Unit, partSeries } from './series';
import { ChartLegend, LegendItem } from '../../ui/chart-legend/chart-legend';

const unitOptions: readonly SegmentedOption<Unit>[] = [
  { value: 'share', label: 'Podíl v %', icon: 'chart-pie' },
  { value: 'value', label: 'Hodnota v Kč', icon: 'cash' },
];

/** A whole percentage for the value axis: `25 %`. */
const formatAxisShare = (value: number) => `${String(Math.round(value * 100))} %`;

/** The parts by day over the period: stacked, or lines where tags overlap. */
@Component({
  selector: 'app-history-card',
  imports: [ChartLegend, LegendItem, Button, Card, LineChart, Segmented],
  templateUrl: './history-card.html',
  styleUrl: './history-card.css',
})
export class HistoryCard {
  readonly item = input.required<AllocationItem>();
  readonly breakdown = input.required<Breakdown>();
  readonly tags = input(false);

  protected readonly selection = inject(Selection);
  protected readonly state = inject(AllocationState);
  protected readonly unitOptions = unitOptions;
  protected readonly zoomBackLabels = zoomBackLabels;
  protected readonly formatDay = formatDay;

  protected readonly parts = computed(() => partSeries(this.item(), this.breakdown().parts, this.tags()));
  protected readonly subtitle = computed(() =>
    this.tags() ? 'štítky se překrývají, proto čáry místo skládaných ploch' : 'po dnech období',
  );
  protected readonly series = computed<ChartSeries[]>(() => {
    const share = this.state.unit() === 'share';
    return this.parts().map((part) => ({
      key: part.key,
      name: part.name,
      kind: this.tags() ? 'line' : 'stacked',
      color: `--color-${part.tone}`,
      values: share ? part.shares : part.values.map((value) => (this.tags() ? value : Math.max(value, 0))),
    }));
  });
  protected readonly formatAxis = computed(() => (this.state.unit() === 'share' ? formatAxisShare : formatCompact));
  /** The stacked shares fill the axis; tags can reach past it or below zero. */
  protected readonly max = computed(() => (this.state.unit() === 'share' && !this.tags() ? 1 : undefined));
  protected readonly tooltip = computed(() => {
    const parts = this.parts();
    return (index: number): ChartTooltipRow[] =>
      parts.map((part) => ({
        label: part.name,
        tone: part.tone,
        text: formatMoney(part.values[index] ?? 0),
        share: formatShare(part.shares[index] ?? 0),
      }));
  });
}
