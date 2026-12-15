import {
  Component,
  DestroyRef,
  ElementRef,
  ViewEncapsulation,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import type { EChartsType } from 'echarts/core';
import { axisLabels } from './axis';

/** A line of values by day: `area` is solid and filled, `step` dashed and stepped. */
export interface ChartSeries {
  name: string;
  values: readonly number[];
  kind: 'area' | 'step';
}

/** A row of the day's popup; `trend` colours the text as a gain or a loss. */
export interface ChartTooltipRow {
  label: string;
  text: string;
  trend?: number;
}

const escapes: Record<string, string> = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };

function escape(text: string): string {
  return text.replace(/[&<>"']/g, (character) => escapes[character] ?? character);
}

/**
 * A line chart of series by day, drawn by Apache ECharts, which loads with the first chart. Pointing at a day or
 * touching it shows the day's popup; colours and fonts come from the tokens.
 */
@Component({
  selector: 'app-line-chart',
  template: '',
  styleUrl: './line-chart.css',
  encapsulation: ViewEncapsulation.None,
  host: { role: 'img', '[attr.aria-label]': 'label()', '[class.amounts]': 'amounts()' },
})
export class LineChart {
  readonly label = input.required<string>();
  /** Calendar days of the API, one per value of every series. */
  readonly days = input.required<readonly string[]>();
  readonly series = input.required<readonly ChartSeries[]>();
  readonly formatAxis = input.required<(value: number) => string>();
  readonly formatDay = input.required<(day: string) => string>();
  readonly tooltip = input.required<(index: number) => readonly ChartTooltipRow[]>();
  /** The values are amounts: the value axis and the popup's values blur in the private mode. */
  readonly amounts = input(false);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly chart = signal<EChartsType | undefined>(undefined);
  private readonly labels = computed(() => axisLabels(this.days()));

  private destroyed = false;
  private observer?: ResizeObserver;
  private drawn = false;

  constructor() {
    afterNextRender(() => {
      void this.load();
    });

    effect(() => {
      const chart = this.chart();
      if (chart) this.draw(chart);
    });

    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.observer?.disconnect();
      this.chart()?.dispose();
    });
  }

  private async load(): Promise<void> {
    const { init } = await import('./echarts');
    if (this.destroyed) return;
    const chart = init(this.host, undefined, { renderer: 'canvas' });
    this.observer = new ResizeObserver(() => {
      chart.resize();
    });
    this.observer.observe(this.host);
    // Covers the labels of the value axis, which the canvas draws.
    const veil = this.host.ownerDocument.createElement('span');
    veil.className = 'chart-axis-veil';
    this.host.append(veil);
    chart.on('finished', () => {
      // The first frame comes before the first option, with no grid yet; the last can come after disposal.
      if (!this.drawn || chart.isDisposed()) return;
      const [left] = chart.convertToPixel({ gridIndex: 0 }, [0, 0]);
      this.host.style.setProperty('--chart-axis-width', `${String(left)}px`);
    });
    this.chart.set(chart);
  }

  private draw(chart: EChartsType): void {
    this.drawn = true;
    const style = getComputedStyle(this.host);
    const token = (name: string) => style.getPropertyValue(name).trim();
    const font = token('--font-family');
    const numeric = token('--font-family-numeric');
    const labels = this.labels();
    const days = this.days();
    const tooltip = this.tooltip();
    const formatDay = this.formatDay();
    const formatAxis = this.formatAxis();
    const valueClass = this.amounts() ? 'chart-value private-value' : 'chart-value';

    chart.setOption(
      {
        animation: false,
        grid: { left: 0, right: 8, top: 8, bottom: 0, containLabel: true },
        textStyle: { fontFamily: font },
        tooltip: {
          trigger: 'axis',
          confine: true,
          backgroundColor: token('--color-surface-raised'),
          borderColor: token('--color-border-strong'),
          padding: 0,
          axisPointer: { type: 'line', lineStyle: { color: token('--color-border-dashed'), type: 'solid' } },
          formatter: (params: unknown) => {
            const index = Array.isArray(params)
              ? (params[0] as { dataIndex?: number } | undefined)?.dataIndex
              : undefined;
            const day = index === undefined ? undefined : days[index];
            if (index === undefined || day === undefined) return '';
            const rows = tooltip(index)
              .map((row) => {
                const tone = row.trend === undefined ? '' : row.trend > 0 ? ' gain' : row.trend < 0 ? ' loss' : '';
                return `<span class="chart-label">${escape(row.label)}</span><span class="${valueClass}${tone}">${escape(row.text)}</span>`;
              })
              .join('');
            return `<div class="chart-tooltip"><span class="chart-day">${escape(formatDay(day))}</span>${rows}</div>`;
          },
        },
        xAxis: {
          type: 'category',
          data: [...days],
          boundaryGap: false,
          axisLine: { show: false },
          axisTick: { show: false },
          axisLabel: {
            interval: (index: number) => (labels[index] ?? '') !== '',
            formatter: (_: string, index: number) => labels[index] ?? '',
            color: token('--color-text-muted'),
            fontFamily: font,
            hideOverlap: true,
          },
        },
        yAxis: {
          type: 'value',
          scale: true,
          splitNumber: 4,
          splitLine: { lineStyle: { color: token('--color-divider') } },
          axisLabel: { formatter: formatAxis, color: token('--color-text-muted'), fontFamily: numeric },
        },
        series: this.series().map((series) =>
          series.kind === 'area'
            ? {
                type: 'line',
                name: series.name,
                data: [...series.values],
                showSymbol: false,
                symbolSize: 9,
                lineStyle: { color: token('--color-chart-line'), width: 2 },
                itemStyle: { color: token('--color-chart-line'), borderColor: token('--color-background') },
                areaStyle: {
                  color: {
                    type: 'linear',
                    x: 0,
                    y: 0,
                    x2: 0,
                    y2: 1,
                    colorStops: [
                      { offset: 0, color: token('--color-chart-area') },
                      { offset: 1, color: token('--color-chart-area-end') },
                    ],
                  },
                },
              }
            : {
                type: 'line',
                name: series.name,
                data: [...series.values],
                step: 'end',
                showSymbol: false,
                symbolSize: 7,
                lineStyle: { color: token('--color-text-muted'), width: 1.6, type: [4, 4] },
                itemStyle: { color: token('--color-text-muted'), borderColor: token('--color-background') },
              },
        ),
      },
      { notMerge: true },
    );
  }
}
