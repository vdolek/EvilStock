import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import type { BenchmarkComparisonItem } from '../../api/generated/model';
import { zoomBackLabels } from '../../investments/period';
import { Selection } from '../../investments/selection';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { formatAxisPercent, formatCompact, formatDay, formatMoney, formatPercent } from '../../ui/format';
import { ChartSeries, ChartTooltipRow, LineChart } from '../../ui/line-chart/line-chart';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { infoOf } from './benchmarks';
import { ChartLegend, LegendItem } from '../../ui/chart-legend/chart-legend';

/** The chart a phone shows. */
type ComparisonChart = 'return' | 'shadow';

const chartOptions: readonly SegmentedOption<ComparisonChart>[] = [
  { value: 'return', label: 'Výnos', icon: 'percentage' },
  { value: 'shadow', label: 'Stínové portfolio', icon: 'ghost-2' },
];

/** A line of a chart's legend: `bold` the selection, `line` a benchmark in its colour, `dotted` muted. */
interface LegendLine {
  name: string;
  /** The name on a phone. */
  shortName: string;
  style: 'bold' | 'line' | 'dotted';
  tone: string;
}

/** A benchmark with a comparison, drawn in both charts. */
interface ChartBenchmark {
  name: string;
  shortName: string;
  tone: string;
  returns: number[];
  shadowValues: number[];
}

/** The selection's time-weighted return against the benchmarks', and its value against their shadow portfolios. */
@Component({
  selector: 'app-comparison-charts',
  imports: [ChartLegend, LegendItem, Button, Card, LineChart, NgTemplateOutlet, Segmented],
  templateUrl: './comparison-charts.html',
  styleUrl: './comparison-charts.css',
})
export class ComparisonCharts {
  readonly item = input.required<BenchmarkComparisonItem>();

  protected readonly selection = inject(Selection);
  protected readonly chartOptions = chartOptions;
  protected readonly zoomBackLabels = zoomBackLabels;
  protected readonly formatDay = formatDay;
  protected readonly formatAxisPercent = formatAxisPercent;
  protected readonly formatCompact = formatCompact;
  protected readonly chart = signal<ComparisonChart>('return');

  protected readonly days = computed(() => this.item().days.map((day) => day.day));
  private readonly benchmarks = computed<ChartBenchmark[]>(() =>
    this.item().benchmarks.flatMap((benchmark) => {
      const result = benchmark.result;
      if (!result) return [];
      const info = infoOf(benchmark.benchmark);
      return [
        {
          name: info.name,
          shortName: info.shortName,
          tone: info.tone,
          returns: result.days.map((day) => day.return),
          shadowValues: result.days.map((day) => day.shadowValue),
        },
      ];
    }),
  );

  protected readonly returnLegend = computed<LegendLine[]>(() => [
    { name: 'Výběr', shortName: 'Výběr', style: 'bold', tone: 'chart-selection' },
    ...this.benchmarks().map((benchmark) => ({
      name: benchmark.name,
      shortName: benchmark.shortName,
      style: 'line' as const,
      tone: benchmark.tone,
    })),
  ]);
  protected readonly shadowLegend = computed<LegendLine[]>(() => [
    { name: 'Hodnota výběru', shortName: 'Výběr', style: 'bold', tone: 'chart-selection' },
    ...this.benchmarks().map((benchmark) => ({
      name: `Stínové · ${benchmark.name}`,
      shortName: benchmark.shortName,
      style: 'line' as const,
      tone: benchmark.tone,
    })),
    { name: 'Vloženo', shortName: 'Vloženo', style: 'dotted', tone: 'chart-muted' },
  ]);

  protected readonly returnSeries = computed<ChartSeries[]>(() => [
    {
      name: 'Výběr',
      kind: 'line',
      color: '--color-chart-line',
      weight: 'bold',
      values: this.item().days.map((day) => day.timeWeightedReturn),
    },
    ...this.benchmarks().map((benchmark) => ({
      name: benchmark.name,
      kind: 'line' as const,
      color: `--color-${benchmark.tone}`,
      weight: 'thin' as const,
      values: benchmark.returns,
    })),
  ]);
  protected readonly shadowSeries = computed<ChartSeries[]>(() => [
    {
      name: 'Hodnota výběru',
      kind: 'area',
      tone: 'value',
      color: '--color-chart-line',
      weight: 'bold',
      values: this.item().days.map((day) => day.value),
    },
    ...this.benchmarks().map((benchmark) => ({
      name: `Stínové · ${benchmark.name}`,
      kind: 'line' as const,
      color: `--color-${benchmark.tone}`,
      weight: 'thin' as const,
      values: benchmark.shadowValues,
    })),
    { name: 'Vloženo', kind: 'dotted', values: this.item().days.map((day) => day.deposited) },
  ]);

  protected readonly returnTooltip = computed(() => {
    const days = this.item().days;
    const benchmarks = this.benchmarks();
    return (index: number): ChartTooltipRow[] => [
      { label: 'Výběr', tone: 'chart-selection', text: formatPercent(days[index]?.timeWeightedReturn ?? 0) },
      ...benchmarks.map((benchmark) => ({
        label: benchmark.name,
        tone: benchmark.tone,
        text: formatPercent(benchmark.returns[index] ?? 0),
      })),
    ];
  });
  protected readonly shadowTooltip = computed(() => {
    const days = this.item().days;
    const benchmarks = this.benchmarks();
    return (index: number): ChartTooltipRow[] => [
      { label: 'Výběr', tone: 'chart-selection', text: formatMoney(days[index]?.value ?? 0) },
      ...benchmarks.map((benchmark) => ({
        label: benchmark.name,
        tone: benchmark.tone,
        text: formatMoney(benchmark.shadowValues[index] ?? 0),
      })),
      { label: 'Vloženo', text: formatMoney(days[index]?.deposited ?? 0) },
    ];
  });
}
