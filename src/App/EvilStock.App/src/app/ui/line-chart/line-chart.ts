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
  output,
  signal,
  untracked,
} from '@angular/core';
import type { EChartsType } from 'echarts/core';
import { axisLabels, columnLabels } from './axis';
import { ChartBand, bandHeights } from './band';
import { DayRange } from '../calendar/day';
import { RangeDrag, columnRange } from './range';
import { ChartMarkers, MarkerGroup, groupMarkers } from './markers';
import { placeTooltip } from './tooltip-place';
import { weekSample } from './weeks';
import { amountScale } from '../private/amount-scale';

/** The space between the day's line and its popup, in pixels, which the popup's arrow almost fills. */
const tooltipGap = 10;
/** Starts the echarts id of a series with a key. */
const keyPrefix = 'key:';

/** The sizes ECharts gives a popup's position: of its content and of the chart. */
interface TooltipSize {
  contentSize: [number, number];
  viewSize: [number, number];
}

/** Markers closer than this, in pixels, are drawn as one. */
const markerGap = 22;

/** The height of the scrollbar of columns and the space it takes under the chart, in pixels. */
const scrollbarHeight = 8;
const scrollbarSpace = 22;

/** The strip's height and the space of the day labels under it, in pixels. */
const stripHeight = 44;
const stripGap = 14;
const dayLabelsHeight = 24;

/**
 * The colour of an area: the value, the profit or the return; of a bar: the deposits or the outflows; of a dashed
 * line: a scenario of a projection.
 */
export type ChartTone =
  'value' | 'profit' | 'return' | 'deposits' | 'outflows' | 'pessimistic' | 'realistic' | 'optimistic';

const toneTokens: Record<ChartTone, readonly [line: string, area: string, areaEnd: string]> = {
  value: ['--color-chart-line', '--color-chart-area', '--color-chart-area-end'],
  profit: ['--color-chart-profit', '--color-chart-profit-area', '--color-chart-profit-area-end'],
  return: ['--color-chart-return', '--color-chart-return-area', '--color-chart-return-area-end'],
  deposits: ['--color-chart-deposits', '--color-chart-deposits', '--color-chart-deposits'],
  outflows: ['--color-chart-marker', '--color-chart-marker', '--color-chart-marker'],
  pessimistic: ['--color-scenario-pessimistic', '--color-scenario-pessimistic', '--color-scenario-pessimistic'],
  realistic: ['--color-scenario-realistic', '--color-scenario-realistic', '--color-scenario-realistic'],
  optimistic: ['--color-scenario-optimistic', '--color-scenario-optimistic', '--color-scenario-optimistic'],
};

/** A line of values by day: `area` is solid and filled in its tone, `faint` a thin pale line in its tone, `step` dashed
 * and stepped, `dashed` a dashed line in its tone, `dotted` a muted dotted line; `bar` draws a column of each value in
 * its tone, the bars stacked, and `level` a dashed line across the chart at its first value. `stacked` fills its colour
 * on top of the stacked series before it, `line` is a solid line in its colour. */
export interface ChartSeries {
  name: string;
  /** None where the day has no value. */
  values: readonly (number | null)[];
  kind: 'area' | 'faint' | 'step' | 'dashed' | 'dotted' | 'bar' | 'level' | 'stacked' | 'line';
  tone?: ChartTone;
  /** The token of the colour of a `stacked`, `line`, `area` or `bar` series. */
  color?: string;
  /** A `line` or `area` drawn `bold` stands out over the others, which `thin` draws lighter. */
  weight?: 'bold' | 'thin';
  /** What names a `stacked` or `line` series to `highlighted` and `hoverSeries`. */
  key?: string;
  /** A `bar` series drawn pale and hatched in its colour, such as a forecast. */
  hatched?: boolean;
}

/** A vertical line at a day with a label at its top, such as today; on columns it stands before the column. */
export interface ChartMark {
  index: number;
  label: string;
}

/** A trade on a day: a triangle at its value, pointing up for a buy and down for a sale. */
export interface ChartPoint {
  index: number;
  value: number;
  up: boolean;
}

/** Values of each day drawn stepped and filled in a low band under the chart, such as the pieces held. */
export interface ChartStrip {
  name: string;
  values: readonly number[];
}

/**
 * The days a column of a bar chart stands for; a part of its month is drawn hatched. A label replaces its month; a
 * second line of it is smaller.
 */
export interface ChartColumn extends DayRange {
  partial: boolean;
  label?: string;
}

/**
 * The text above a column: an amount the private mode blurs, shortened where a column is narrower, and a change
 * coloured as a gain or a loss.
 */
export interface ChartColumnTop {
  text: string;
  short: string;
  change?: string;
  trend?: number;
}

/** A scenario of a projection, whose colour marks its line and its row of the popup. */
export type ChartScenario = 'pessimistic' | 'realistic' | 'optimistic';

/**
 * A row of the day's popup; `trend` colours the text as a gain or a loss, `scenario` in the scenario's colour. `tone`
 * is the class of a dot's colour before the label, and `share` a percentage after an amount, readable in the private
 * mode.
 */
export interface ChartTooltipRow {
  label: string;
  text: string;
  trend?: number;
  scenario?: ChartScenario;
  tone?: string;
  share?: string;
}

const escapes: Record<string, string> = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };

/** The style of a line by its weight: a bold one is wider with a glow in its colour, a thin one narrower and paler. */
function lineWeight(color: string, weight: ChartSeries['weight'], width: number) {
  if (weight === 'bold') return { color, width: 3, shadowColor: color, shadowBlur: 10 };
  if (weight === 'thin') return { color, width: 1.5, opacity: 0.8 };
  return { color, width };
}

/** A colour of a token, `#rrggbb`, at a sixth of its opacity; another form as it is. */
function faded(color: string): string {
  return /^#[\da-f]{6}$/i.test(color) ? `${color}2a` : color;
}

function escape(text: string): string {
  return text.replace(/[&<>"']/g, (character) => escapes[character] ?? character);
}

/**
 * A line chart of series by day, drawn by Apache ECharts, which loads with the first chart. Pointing at a day or
 * touching it shows the day's popup; a selectable chart chooses a range of days by a mouse drag, which Escape cancels.
 * Markers sit on a rail under the chart: pointing at one, focusing it or touching it shows its popup, and clicking a
 * mark of several days chooses their range. Colours and fonts come from the tokens.
 */
@Component({
  selector: 'app-line-chart',
  template: `<div class="chart-plot" role="img" [attr.aria-label]="label()"></div>
    @if (markers(); as markers) {
      <div class="chart-markers" role="group" [attr.aria-label]="markers.title(markers.items.length)"></div>
    }`,
  styleUrl: './line-chart.css',
  encapsulation: ViewEncapsulation.None,
  host: {
    '[class.marked]': 'markers() !== undefined',
    '[class.amounts]': 'amounts()',
    '[class.selectable]': 'selectable()',
    '[class.stripped]': 'strip() !== undefined',
    '(pointerdown)': 'startRange($event)',
    '(pointermove)': 'moveRange($event)',
    '(pointerup)': 'endRange($event)',
    '(pointercancel)': 'clearRange()',
    '(lostpointercapture)': 'clearRange()',
    '(document:keydown.escape)': 'cancelRange($event)',
    '(document:pointerdown)': 'leaveMarker($event)',
  },
})
export class LineChart {
  readonly label = input.required<string>();
  /** Calendar days of the API, one per value of every series; a long daily series is drawn one point a week. */
  readonly days = input.required<readonly string[]>();
  readonly series = input.required<readonly ChartSeries[]>();
  readonly formatAxis = input.required<(value: number) => string>();
  readonly formatDay = input.required<(day: string) => string>();
  /** The rows of the popup of the day at an index of `days`. */
  readonly tooltip = input.required<(index: number) => readonly ChartTooltipRow[]>();
  /** The values are amounts: the value axis and the popup's values blur in the private mode. */
  readonly amounts = input(false);
  /** A solid line marks zero on the value axis. */
  readonly zeroLine = input(false);
  /** A mouse drag across the chart chooses a range of days. */
  readonly selectable = input(false);
  readonly selectRange = output<DayRange>();
  /** Events under the chart; the rail keeps its place while it is given, even with no markers. */
  readonly markers = input<ChartMarkers>();
  /** Each value stands for these days instead of one: the chart draws columns, `days` holds their first days. */
  readonly columns = input<readonly ChartColumn[]>();
  /** Trades marked on the chart. */
  readonly points = input<readonly ChartPoint[]>();
  /** A band under the chart that shares its days. */
  readonly strip = input<ChartStrip>();
  /** An area filled between two lines. */
  readonly spread = input<ChartBand>();
  /** A vertical line with a label. */
  readonly mark = input<ChartMark>();
  /** The text above each column; none above a column without one. */
  readonly tops = input<readonly (ChartColumnTop | undefined)[]>();
  /**
   * The narrowest column in pixels: columns that do not fit show the last ones, and a scrollbar under the chart moves
   * to the older.
   */
  readonly minColumnWidth = input<number>();
  /** The top of the value axis, which then starts at zero. */
  readonly max = input<number>();
  /** The key of the `stacked` or `line` series drawn out while the others fade. */
  readonly highlighted = input<string>();
  /** The key of the `stacked` or `line` series under the pointer, none once it leaves. */
  readonly hoverSeries = output<string | undefined>();

  /** The axis label of each given day. */
  private readonly givenLabels = computed(() => {
    const columns = this.columns();
    if (columns?.some((column) => column.label !== undefined)) return columns.map((column) => column.label ?? '');
    return columns ? columnLabels(columns) : axisLabels(this.days());
  });
  /**
   * The indexes of the given days the chart draws; none where it draws all. The days of labels, markers, trades and
   * the mark stay, and so do the days a stepped line or the strip changes.
   */
  private readonly kept = computed(() => {
    if (this.columns()) return undefined;
    const stepped = [
      ...this.series()
        .filter((series) => series.kind === 'step')
        .map((series) => series.values),
      ...[this.strip()?.values].filter((values) => values !== undefined),
    ];
    const pinned = [
      ...this.givenLabels().flatMap((label, index) => (label ? [index] : [])),
      ...(this.markers()?.items ?? []).map((marker) => marker.index),
      ...(this.points() ?? []).map((point) => point.index),
      ...[this.mark()?.index].filter((index) => index !== undefined),
      ...stepped.flatMap((values) =>
        values.flatMap((value, index) => (index > 0 && value !== values[index - 1] ? [index] : [])),
      ),
    ];
    return weekSample(this.days(), pinned);
  });
  /** The drawn index of each kept given index. */
  private readonly drawnIndex = computed(() => new Map(this.kept()?.map((given, drawn) => [given, drawn])));
  private readonly drawnDays = computed(() => this.pick(this.days()));
  private readonly drawnSeries = computed(() =>
    this.series().map((series) => ({ ...series, values: this.pick(series.values) })),
  );
  private readonly drawnTooltip = computed(() => {
    const tooltip = this.tooltip();
    const kept = this.kept();
    return kept ? (index: number) => tooltip(kept[index] ?? index) : tooltip;
  });
  private readonly drawnMarkers = computed(() => {
    const markers = this.markers();
    return (
      markers && {
        ...markers,
        items: markers.items.map((marker) => ({ ...marker, index: this.drawnAt(marker.index) })),
      }
    );
  });
  private readonly drawnPoints = computed(() =>
    this.points()?.map((point) => ({ ...point, index: this.drawnAt(point.index) })),
  );
  private readonly drawnStrip = computed(() => {
    const strip = this.strip();
    return strip && { ...strip, values: this.pick(strip.values) };
  });
  private readonly drawnSpread = computed(() => {
    const band = this.spread();
    return band && { lower: this.pick(band.lower), upper: this.pick(band.upper) };
  });
  private readonly drawnMark = computed(() => {
    const mark = this.mark();
    return mark && { ...mark, index: this.drawnAt(mark.index) };
  });

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly chart = signal<EChartsType | undefined>(undefined);
  private readonly width = signal(0);
  /** The first column shown where not all columns fit; none where they do. */
  private readonly firstShown = computed(() => {
    const columns = this.columns();
    const min = this.minColumnWidth();
    if (!columns || min === undefined) return undefined;
    // The value axis takes about this many pixels.
    const fit = Math.max(Math.floor((this.width() - 56) / min), 1);
    return columns.length > fit ? columns.length - fit : undefined;
  });
  private readonly labels = computed(() => this.pick(this.givenLabels()));

  /** Amounts show multiplied by the factor of the private mode's sample amounts. */
  private readonly shown = computed(() => {
    const scale = this.amounts() ? amountScale() : 1;
    const times = (value: number | null) => (value === null ? null : value * scale);
    const band = this.drawnSpread();
    return {
      series: this.drawnSeries().map((series) => ({ ...series, values: series.values.map(times) })),
      band: band && { lower: band.lower.map(times), upper: band.upper.map(times) },
      points: (this.drawnPoints() ?? []).map((point) => ({ ...point, value: point.value * scale })),
    };
  });

  /** The values at the drawn days. */
  private pick<T>(values: readonly T[]): readonly T[] {
    const kept = this.kept();
    return kept ? kept.map((index) => values[index]) : values;
  }

  /** The drawn index of a given index that the sample pins. */
  private drawnAt(index: number): number {
    return this.drawnIndex().get(index) ?? index;
  }

  private destroyed = false;
  private observer?: ResizeObserver;
  private drawn = false;
  private readonly drag = new RangeDrag();
  private band?: HTMLElement;
  /** The positions the rail was last drawn at. */
  private railKey = '';
  private tip?: HTMLElement;
  private shownGroup?: HTMLButtonElement;
  /** The positions the texts above the columns and the column's mark were last drawn at. */
  private overlayKey = '';
  /** The first column the user scrolled to, kept while the same columns are drawn again. */
  private scrolled?: { columns: string; start: number };

  constructor() {
    afterNextRender(() => {
      void this.load();
    });

    effect(() => {
      const chart = this.chart();
      if (chart) this.draw(chart);
    });

    effect(() => {
      const chart = this.chart();
      const key = this.highlighted();
      if (chart) this.highlight(chart, key);
    });

    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.observer?.disconnect();
      this.chart()?.dispose();
    });
  }

  /** Draws out the series with the key and fades the others; with none, draws all alike. */
  private highlight(chart: EChartsType, key: string | undefined): void {
    chart.dispatchAction({ type: 'downplay' });
    if (key !== undefined) chart.dispatchAction({ type: 'highlight', seriesId: keyPrefix + key });
  }

  private async load(): Promise<void> {
    const { init } = await import('./echarts');
    if (this.destroyed) return;
    const plot = this.host.querySelector<HTMLElement>('.chart-plot');
    if (!plot) return;
    const chart = init(plot, undefined, { renderer: 'canvas' });
    this.width.set(this.host.clientWidth);
    this.observer = new ResizeObserver(() => {
      chart.resize();
      this.width.set(this.host.clientWidth);
    });
    this.observer.observe(this.host);
    // An area or its line reports only its series' index, which leads to the id that carries the key.
    chart.on('mouseover', { componentType: 'series' }, (event: { seriesIndex?: number }) => {
      const { series } = chart.getOption() as { series?: { id?: unknown }[] };
      const id = event.seriesIndex === undefined ? undefined : series?.[event.seriesIndex]?.id;
      this.hoverSeries.emit(
        typeof id === 'string' && id.startsWith(keyPrefix) ? id.slice(keyPrefix.length) : undefined,
      );
    });
    chart.on('mouseout', { componentType: 'series' }, () => {
      this.hoverSeries.emit(undefined);
    });
    chart.on('datazoom', () => {
      this.scrolled = { columns: this.columnsKey(), start: this.windowStart(chart) };
    });
    chart.on('globalout', () => {
      this.hoverSeries.emit(undefined);
    });
    // Covers the labels of the value axis, which the canvas draws.
    const veil = this.host.ownerDocument.createElement('span');
    veil.className = 'chart-axis-veil';
    this.host.append(veil);
    chart.on('finished', () => {
      // The first frame comes before the first option, with no grid yet; the last can come after disposal.
      if (!this.drawn || chart.isDisposed()) return;
      const [first] = chart.convertToPixel({ gridIndex: 0 }, [this.windowStart(chart), 0]);
      // A column's centre lies half a column right of the value axis.
      const left = this.columns() ? first - this.columnWidth(chart) / 2 : first;
      this.host.style.setProperty('--chart-axis-width', `${String(left)}px`);
      this.placeMarkers(chart);
      this.placeOverlay(chart);
    });
    this.chart.set(chart);
  }

  protected startRange(event: PointerEvent): void {
    if (!this.selectable() || event.pointerType !== 'mouse' || event.button !== 0) return;
    if (event.target instanceof Element && event.target.closest('.chart-markers')) return;
    const start = this.indexAt(event);
    if (start === undefined) return;
    this.clearRange();
    event.preventDefault();
    this.host.setPointerCapture(event.pointerId);
    const document = this.host.ownerDocument;
    const band = document.createElement('div');
    band.className = 'chart-range';
    band.setAttribute('aria-hidden', 'true');
    band.append(document.createElement('span'), document.createElement('span'));
    this.host.append(band);
    this.band = band;
    this.drag.begin(start);
    this.showRange();
  }

  protected moveRange(event: PointerEvent): void {
    if (!this.drag.span) return;
    const end = this.indexAt(event);
    if (end === undefined) return;
    this.drag.follow(end);
    this.showRange();
  }

  protected endRange(event: PointerEvent): void {
    const span = this.drag.span;
    if (!span) return;
    const columns = this.columns();
    const end = this.indexAt(event);
    const chosen = columns
      ? columnRange(columns, span.start, end ?? span.end)
      : this.drag.finish(this.drawnDays(), end);
    this.clearRange();
    if (chosen) this.selectRange.emit(chosen);
  }

  /** Escape drops the range being dragged; releasing the mouse then chooses nothing. */
  protected cancelRange(event: Event): void {
    if (!this.drag.span) return;
    event.preventDefault();
    this.clearRange();
  }

  protected clearRange(): void {
    this.band?.remove();
    this.band = undefined;
    this.drag.cancel();
  }

  /** The day index under the pointer, a fraction between days. */
  private indexAt(event: PointerEvent): number | undefined {
    const chart = this.chart();
    if (!chart || !this.drawn || chart.isDisposed()) return undefined;
    const x = event.clientX - this.host.getBoundingClientRect().left;
    const [index] = chart.convertFromPixel({ gridIndex: 0 }, [x, 0]);
    return Number.isFinite(index) ? index : undefined;
  }

  private showRange(): void {
    const chart = this.chart();
    const range = this.drag.span;
    const band = this.band;
    if (!chart || !range || !band) return;
    const days = this.drawnDays();
    const formatDay = this.formatDay();
    const [first, last] = [range.start, range.end]
      .map((index) => Math.min(Math.max(Math.round(index), 0), days.length - 1))
      .sort((a, b) => a - b);
    // A column's band reaches halfway to its neighbours.
    const half = this.columns() ? this.columnWidth(chart) / 2 : 0;
    const [left] = chart.convertToPixel({ gridIndex: 0 }, [first, 0]);
    const [right] = chart.convertToPixel({ gridIndex: 0 }, [last, 0]);
    band.style.setProperty('--range-left', `${String(left - half)}px`);
    band.style.setProperty('--range-width', `${String(right - left + 2 * half)}px`);
    const [from, to] = band.children;
    from.textContent = formatDay(days[first]);
    to.textContent = formatDay(days[last]);
  }

  private columnWidth(chart: EChartsType): number {
    if (this.drawnDays().length < 2) return this.host.clientWidth;
    const [first] = chart.convertToPixel({ gridIndex: 0 }, [0, 0]);
    const [second] = chart.convertToPixel({ gridIndex: 0 }, [1, 0]);
    return second - first;
  }

  /** Draws the rail's marks where the chart puts their days, unless they are already there. */
  private placeMarkers(chart: EChartsType): void {
    const rail = this.host.querySelector<HTMLElement>('.chart-markers');
    const markers = this.drawnMarkers();
    if (!rail || !markers) return;
    const days = this.drawnDays();
    const placed = markers.items
      .filter((marker) => marker.index >= 0 && marker.index < days.length)
      .map((marker) => ({ marker, x: chart.convertToPixel({ gridIndex: 0 }, [marker.index, 0])[0] }));
    const groups = groupMarkers(placed, markerGap);
    const key = JSON.stringify(groups.map((group) => [group.x, group.markers]));
    if (key === this.railKey && rail.childElementCount === groups.length) return;
    this.railKey = key;
    this.hideMarker();
    rail.replaceChildren(...groups.map((group) => this.markerButton(group, markers)));
  }

  /** The first column the scrollbar shows, the first of all without one. */
  private windowStart(chart: EChartsType): number {
    const count = this.columns()?.length ?? 0;
    if (this.firstShown() === undefined || count < 2) return 0;
    const { dataZoom } = chart.getOption() as { dataZoom?: { start?: number }[] };
    return Math.round(((dataZoom?.[0]?.start ?? 0) / 100) * (count - 1));
  }

  private columnsKey(): string {
    const columns = this.columns() ?? [];
    return `${columns[0]?.from ?? ''}:${String(columns.length)}`;
  }

  /** The columns the scrollbar shows: the last ones, or as many from where the user scrolled to. */
  private window(firstShown: number, count: number): { startValue: number; endValue: number } {
    const scrolled = this.scrolled?.columns === this.columnsKey() ? this.scrolled.start : undefined;
    const start = Math.min(scrolled ?? firstShown, firstShown);
    return { startValue: start, endValue: start + count - 1 - firstShown };
  }

  /** Draws the texts above the shown columns and the mark before its column where the chart puts them. */
  private placeOverlay(chart: EChartsType): void {
    const columns = this.columns();
    const tops = this.tops() ?? [];
    const mark = this.drawnMark();
    let overlay = this.host.querySelector<HTMLElement>('.chart-overlay');
    if (!columns || (tops.length === 0 && !mark)) {
      overlay?.remove();
      this.overlayKey = '';
      return;
    }
    const bars = this.shown().series.filter((series) => series.kind === 'bar');
    const half = this.columnWidth(chart) / 2;
    const [, bottom] = chart.convertToPixel({ gridIndex: 0 }, [0, 0]);
    const placed = tops.flatMap((top, index) => {
      if (!top) return [];
      const total = bars.reduce((sum, series) => sum + Math.max(series.values[index] ?? 0, 0), 0);
      const [x, y] = chart.convertToPixel({ gridIndex: 0 }, [index, total]);
      return chart.containPixel({ gridIndex: 0 }, [x, Math.min(y + 1, bottom - 1)]) ? [{ top, x, y }] : [];
    });
    const markX = mark && chart.convertToPixel({ gridIndex: 0 }, [mark.index, 0])[0] - half;
    const shownMark =
      mark && markX !== undefined && chart.containPixel({ gridIndex: 0 }, [markX + 1, bottom - 1])
        ? { label: mark.label, x: markX }
        : undefined;
    const key = JSON.stringify([placed, shownMark, bottom]);
    if (key === this.overlayKey && overlay) return;
    this.overlayKey = key;
    const document = this.host.ownerDocument;
    if (!overlay) {
      overlay = document.createElement('div');
      overlay.className = 'chart-overlay';
      overlay.setAttribute('aria-hidden', 'true');
      this.host.append(overlay);
    }
    const span = (className: string, text: string) => {
      const element = document.createElement('span');
      element.className = className;
      element.textContent = text;
      return element;
    };
    const items = placed.map(({ top, x, y }) => {
      const element = document.createElement('div');
      element.className = 'chart-top';
      element.style.setProperty('--top-x', `${String(x)}px`);
      element.style.setProperty('--top-y', `${String(y)}px`);
      element.append(
        span('chart-top-amount private-value', top.text),
        span('chart-top-short private-value', top.short),
      );
      if (top.change !== undefined) {
        const trend = top.trend === undefined || top.trend === 0 ? '' : top.trend > 0 ? ' gain' : ' loss';
        element.append(span(`chart-top-change${trend}`, top.change));
      }
      return element;
    });
    if (shownMark) {
      const element = document.createElement('div');
      element.className = 'chart-column-mark';
      element.style.setProperty('--mark-x', `${String(shownMark.x)}px`);
      element.style.setProperty('--mark-bottom', `${String(bottom)}px`);
      element.append(span('chart-column-mark-label', shownMark.label));
      items.push(element);
    }
    overlay.replaceChildren(...items);
    // The full texts, else the short ones, else none where even those are wider than a column.
    const wider = () =>
      [...overlay.querySelectorAll<HTMLElement>('.chart-top')].some((element) => element.offsetWidth > 2 * half - 4);
    overlay.classList.remove('narrow', 'crowded');
    if (wider()) overlay.classList.add('narrow');
    if (wider()) overlay.classList.add('crowded');
  }

  private markerButton(group: MarkerGroup, markers: ChartMarkers): HTMLButtonElement {
    const days = this.drawnDays();
    const formatDay = this.formatDay();
    const indexes = group.markers.map((marker) => marker.index);
    const first = Math.min(...indexes);
    const last = Math.max(...indexes);
    const button = this.host.ownerDocument.createElement('button');
    button.type = 'button';
    button.className = group.markers.length > 1 ? 'chart-marker group' : 'chart-marker';
    button.style.setProperty('--marker-x', `${String(group.x)}px`);
    const when = first === last ? formatDay(days[first]) : `${formatDay(days[first])} – ${formatDay(days[last])}`;
    button.setAttribute('aria-label', `${markers.title(group.markers.length)}, ${when}`);
    if (group.markers.length > 1) button.textContent = String(group.markers.length);
    const show = () => {
      this.showMarker(button, group, markers, when, first !== last);
    };
    button.addEventListener('pointerenter', show);
    button.addEventListener('focus', show);
    button.addEventListener('pointerleave', () => {
      if (this.host.ownerDocument.activeElement !== button) this.hideMarker();
    });
    button.addEventListener('blur', () => {
      this.hideMarker();
    });
    button.addEventListener('click', (event) => {
      if (event instanceof PointerEvent && event.pointerType === 'touch') {
        if (this.shownGroup === button) this.hideMarker();
        else show();
        return;
      }
      if (first !== last && this.selectable()) this.selectRange.emit({ from: days[first], to: days[last] });
    });
    return button;
  }

  private showMarker(
    button: HTMLButtonElement,
    group: MarkerGroup,
    markers: ChartMarkers,
    when: string,
    zoomable: boolean,
  ): void {
    this.hideMarker();
    const document = this.host.ownerDocument;
    const days = this.drawnDays();
    const formatDay = this.formatDay();
    const tip = document.createElement('div');
    tip.className = 'chart-marker-tip';
    tip.setAttribute('aria-hidden', 'true');
    tip.dataset['tooltipSide'] = 'top';
    tip.style.setProperty('--marker-x', `${String(group.x)}px`);
    const cell = (className: string, text: string) => {
      const span = document.createElement('span');
      span.className = className;
      span.textContent = text;
      return span;
    };
    tip.append(cell('chart-day', `${markers.title(group.markers.length)} · ${when}`));
    for (const marker of group.markers) {
      const label = zoomable ? `${formatDay(days[marker.index])} · ${marker.label}` : marker.label;
      tip.append(cell('chart-label', label), cell('chart-value private-value', markers.formatAmount(marker.amount)));
    }
    if (group.markers.length > 1) {
      const total = group.markers.reduce((sum, marker) => sum + marker.amount, 0);
      tip.append(
        cell('chart-label total', 'Celkem'),
        cell('chart-value total private-value', markers.formatAmount(total)),
      );
    }
    if (zoomable && this.selectable()) tip.append(cell('chart-hint', 'Kliknutím přiblížíte'));
    tip.append(cell('tooltip-arrow', ''));
    const guide = document.createElement('span');
    guide.className = 'chart-marker-guide';
    guide.setAttribute('aria-hidden', 'true');
    guide.style.setProperty('--marker-x', `${String(group.x)}px`);
    this.host.append(guide, tip);
    // Keeps the popup inside the chart.
    const width = tip.offsetWidth;
    const left = Math.min(Math.max(group.x - width / 2, 0), Math.max(this.host.clientWidth - width, 0));
    tip.style.setProperty('--tip-left', `${String(left)}px`);
    // The arrow's offset counts from inside the popup's border.
    tip.style.setProperty('--arrow-x', `${String(group.x - left - tip.clientLeft)}px`);
    this.tip = tip;
    this.shownGroup = button;
    button.classList.add('shown');
  }

  /** A touch elsewhere closes the marker's popup, which a tapped button does not always lose by a blur. */
  protected leaveMarker(event: PointerEvent): void {
    if (!this.shownGroup || (event.target instanceof Node && this.shownGroup.contains(event.target))) return;
    this.hideMarker();
  }

  private hideMarker(): void {
    this.tip?.remove();
    this.host.querySelector('.chart-marker-guide')?.remove();
    this.shownGroup?.classList.remove('shown');
    this.tip = undefined;
    this.shownGroup = undefined;
  }

  private draw(chart: EChartsType): void {
    this.drawn = true;
    // A change of the markers draws the chart again, which places them.
    this.drawnMarkers();
    this.railKey = '';
    const style = getComputedStyle(this.host);
    const token = (name: string) => style.getPropertyValue(name).trim();
    const font = token('--font-family');
    const numeric = token('--font-family-numeric');
    const labels = this.labels();
    const days = this.drawnDays();
    const tooltip = this.drawnTooltip();
    const formatDay = this.formatDay();
    const formatAxis = this.formatAxis();
    const columns = this.columns();
    const strip = this.drawnStrip();
    const firstShown = this.firstShown();
    const valueClass = this.amounts() ? 'chart-value private-value' : 'chart-value';
    // A label's second line is smaller.
    const labelOf = new Map(
      days.map((day, index) => [
        day,
        (labels[index] ?? '').replace('\n', '\n{note|') + ((labels[index] ?? '').includes('\n') ? '}' : ''),
      ]),
    );
    const xAxis = {
      type: 'category' as const,
      data: [...days],
      boundaryGap: columns !== undefined,
      axisLine: { show: false },
      axisTick: { show: false },
      axisLabel: {
        // A zoomed axis counts the formatter's index from its first shown day, so the day leads to the label.
        interval: (_: number, day: string) => (labelOf.get(day) ?? '') !== '',
        formatter: (day: string) => labelOf.get(day) ?? '',
        color: token('--color-text-muted'),
        fontFamily: font,
        // Labelled columns show every label.
        hideOverlap: !columns?.some((column) => column.label !== undefined),
        rich: { note: { fontSize: 10, color: token('--color-text-muted'), fontFamily: font } },
      },
    };
    const max = this.max();
    const yAxis = {
      type: 'value' as const,
      scale: !columns && max === undefined && !this.drawnSeries().some((series) => series.kind === 'stacked'),
      ...(max === undefined ? {} : { min: 0, max, interval: max / 4 }),
      splitNumber: 4,
      // Room above the highest column for its text.
      ...(this.tops() ? { boundaryGap: [0, '18%'] } : {}),
      splitLine: { lineStyle: { color: token('--color-divider') } },
      axisLabel: { formatter: formatAxis, color: token('--color-text-muted'), fontFamily: numeric },
    };
    // The strip's grid lines up with the chart's: both start where the widest label of the value axis ends.
    const left = strip ? this.axisWidth(formatAxis, numeric) : 0;

    chart.setOption(
      {
        animation: false,
        grid: strip
          ? [
              { left, right: 8, top: 8, bottom: stripHeight + stripGap + dayLabelsHeight },
              { left, right: 8, bottom: dayLabelsHeight, height: stripHeight },
            ]
          : {
              left: 0,
              right: 8,
              top: this.drawnMark() || this.tops() ? 32 : 8,
              bottom: firstShown === undefined ? 0 : scrollbarSpace,
              containLabel: true,
            },
        dataZoom:
          firstShown === undefined || !columns
            ? []
            : [
                {
                  type: 'slider',
                  xAxisIndex: 0,
                  ...this.window(firstShown, columns.length),
                  zoomLock: true,
                  filterMode: 'none',
                  brushSelect: false,
                  showDetail: false,
                  showDataShadow: false,
                  moveHandleSize: 0,
                  handleSize: 0,
                  height: scrollbarHeight,
                  bottom: 0,
                  left: 'center',
                  width: '100%',
                  borderColor: 'transparent',
                  borderRadius: scrollbarHeight / 2,
                  backgroundColor: token('--color-divider'),
                  fillerColor: token('--color-border-strong'),
                  dataBackground: { lineStyle: { opacity: 0 }, areaStyle: { opacity: 0 } },
                },
              ],
        textStyle: { fontFamily: font },
        tooltip: {
          trigger: 'axis',
          confine: true,
          backgroundColor: token('--color-tooltip'),
          borderColor: token('--color-tooltip-border'),
          padding: 0,
          extraCssText: `border-radius: ${token('--radius-small')}; box-shadow: ${token('--shadow-tooltip')};`,
          position: (pointer: number[], params: unknown, dom: unknown, rect: unknown, size: TooltipSize) =>
            this.positionTooltip(chart, pointer, params, dom, size),
          axisPointer: columns
            ? { type: 'shadow', shadowStyle: { color: token('--color-chart-column') } }
            : { type: 'line', lineStyle: { color: token('--color-border-dashed'), type: 'solid' } },
          formatter: (params: unknown) => {
            const index = Array.isArray(params)
              ? (params[0] as { dataIndex?: number } | undefined)?.dataIndex
              : undefined;
            const day = index === undefined ? undefined : days[index];
            if (index === undefined || day === undefined) return '';
            const rows = tooltip(index)
              .map((row) => {
                const trend = row.trend === undefined ? '' : row.trend > 0 ? ' gain' : row.trend < 0 ? ' loss' : '';
                const tone = row.scenario ? ` scenario scenario-${row.scenario}` : '';
                const dot = row.scenario
                  ? `<span class="chart-dot${tone}"></span>`
                  : row.tone
                    ? `<span class="chart-dot ${escape(row.tone)}"></span>`
                    : '';
                const label = `<span class="chart-label">${dot}${escape(row.label)}</span>`;
                if (row.share === undefined)
                  return `${label}<span class="${valueClass}${trend}${tone}">${escape(row.text)}</span>`;
                return `${label}<span class="chart-value"><span class="private-value">${escape(row.text)}</span><span class="chart-share">${escape(row.share)}</span></span>`;
              })
              .join('');
            return `<div class="chart-tooltip"><span class="chart-day">${escape(formatDay(day))}</span>${rows}<span class="tooltip-arrow"></span></div>`;
          },
        },
        xAxis: strip
          ? [
              { ...xAxis, axisLabel: { ...xAxis.axisLabel, show: false } },
              { ...xAxis, gridIndex: 1 },
            ]
          : xAxis,
        yAxis: strip
          ? [yAxis, { type: 'value', gridIndex: 1, min: 0, show: false, splitLine: { show: false } }]
          : yAxis,
        axisPointer: { link: [{ xAxisIndex: 'all' }] },
        series: [
          ...this.shown().series.map((series, index) => {
            const [line, area, areaEnd] = toneTokens[series.tone ?? 'value'];
            const zero =
              index === 0 && this.zeroLine()
                ? {
                    markLine: {
                      silent: true,
                      symbol: 'none',
                      label: { show: false },
                      lineStyle: { color: token('--color-chart-zero'), type: 'solid', width: 1 },
                      data: [{ yAxis: 0 }],
                    },
                  }
                : {};
            if (series.kind === 'bar') {
              const color = token(series.color ?? line);
              return {
                type: 'bar',
                name: series.name,
                stack: 'columns',
                barWidth: '64%',
                data: series.values.map((value, column) => {
                  const hatched = series.hatched === true;
                  const hatch = hatched ? color : columns?.[column]?.partial ? token('--color-chart-hatch') : undefined;
                  return {
                    value,
                    itemStyle: {
                      color: hatched ? faded(color) : color,
                      borderRadius: (value ?? 0) < 0 ? [0, 0, 3, 3] : [3, 3, 0, 0],
                      decal: hatch && { color: hatch, dashArrayX: [1, 0], dashArrayY: [3, 4], rotation: -Math.PI / 4 },
                    },
                  };
                }),
              };
            }
            if (series.kind === 'stacked' || series.kind === 'line') {
              const color = token(series.color ?? line);
              return {
                type: 'line',
                name: series.name,
                ...(series.key === undefined ? {} : { id: keyPrefix + series.key, triggerLineEvent: true }),
                data: [...series.values],
                showSymbol: false,
                symbolSize: 7,
                emphasis:
                  series.key === undefined
                    ? { disabled: true }
                    : { focus: 'series', lineStyle: { width: 2 }, areaStyle: { opacity: 0.7 } },
                blur: { lineStyle: { opacity: 0.25 }, areaStyle: { opacity: 0.12 } },
                ...(series.kind === 'stacked'
                  ? {
                      stack: 'parts',
                      lineStyle: { color, width: 1.6 },
                      areaStyle: { color, opacity: 0.55 },
                    }
                  : { lineStyle: lineWeight(color, series.weight, 2), z: series.weight === 'bold' ? 4 : 3, ...zero }),
                itemStyle: { color, borderColor: token('--color-background') },
              };
            }
            if (series.kind === 'level')
              return {
                type: 'line',
                name: series.name,
                data: [],
                markLine: {
                  silent: true,
                  symbol: 'none',
                  label: { show: false },
                  lineStyle: { color: token('--color-text-secondary'), type: [5, 4], width: 1.5 },
                  data: [{ yAxis: series.values[0] ?? 0 }],
                },
              };
            if (series.kind === 'dashed' || series.kind === 'dotted') {
              const color = series.kind === 'dashed' ? token(line) : token('--color-text-muted');
              return {
                type: 'line',
                name: series.name,
                data: [...series.values],
                showSymbol: false,
                symbolSize: 8,
                z: 3,
                lineStyle:
                  series.kind === 'dashed' ? { color, width: 1.8, type: [6, 4] } : { color, width: 1.4, type: [2, 3] },
                itemStyle: { color, borderColor: token('--color-background') },
                ...zero,
              };
            }
            if (series.kind === 'faint')
              return {
                type: 'line',
                name: series.name,
                data: [...series.values],
                showSymbol: false,
                symbolSize: 7,
                lineStyle: { color: token(line), width: 1.4, opacity: 0.35 },
                itemStyle: { color: token(line), borderColor: token('--color-background') },
                ...zero,
              };
            return series.kind === 'area'
              ? {
                  type: 'line',
                  name: series.name,
                  data: [...series.values],
                  showSymbol: false,
                  symbolSize: 9,
                  z: series.weight === 'bold' ? 4 : 2,
                  lineStyle: lineWeight(token(series.color ?? line), series.weight, 2),
                  itemStyle: { color: token(line), borderColor: token('--color-background') },
                  areaStyle: {
                    color: {
                      type: 'linear',
                      x: 0,
                      y: 0,
                      x2: 0,
                      y2: 1,
                      colorStops: [
                        { offset: 0, color: token(area) },
                        { offset: 1, color: token(areaEnd) },
                      ],
                    },
                  },
                  ...zero,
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
                  ...zero,
                };
          }),
          ...this.extraSeries(token),
        ],
      },
      { notMerge: true },
    );
    // A new option clears the series' highlight.
    this.highlight(
      chart,
      untracked(() => this.highlighted()),
    );
  }

  /** Puts the day's popup beside the line of the day the pointer is at, its arrow at the day's point of the first line. */
  private positionTooltip(
    chart: EChartsType,
    [pointerX, pointerY]: number[],
    params: unknown,
    dom: unknown,
    { contentSize, viewSize }: TooltipSize,
  ): [number, number] {
    const index = Array.isArray(params) ? (params[0] as { dataIndex?: number } | undefined)?.dataIndex : undefined;
    const lineX = index === undefined ? pointerX : chart.convertToPixel({ gridIndex: 0 }, [index, 0])[0];
    const value =
      index === undefined
        ? undefined
        : this.shown().series.find(
            (series) => series.kind !== 'bar' && series.kind !== 'level' && series.values[index] != null,
          )?.values[index];
    const pointY = value == null ? pointerY : chart.convertToPixel({ gridIndex: 0 }, [index ?? 0, value])[1];
    const place = placeTooltip(lineX, pointY, contentSize, viewSize, tooltipGap);
    if (dom instanceof HTMLElement) {
      dom.dataset['tooltipSide'] = place.side;
      const vertical = place.side === 'left' || place.side === 'right';
      // The arrow's offset counts from inside the popup's border.
      const border = vertical ? dom.clientTop : dom.clientLeft;
      dom.style.setProperty(vertical ? '--arrow-y' : '--arrow-x', `${String(place.arrow - border)}px`);
    }
    // Whole device pixels keep the border sharp where the arrow meets it.
    const ratio = this.host.ownerDocument.defaultView?.devicePixelRatio ?? 1;
    return [Math.round(place.x * ratio) / ratio, Math.round(place.y * ratio) / ratio];
  }

  /** The band, the mark, the trades and the strip. */
  private extraSeries(token: (name: string) => string): object[] {
    const { points, band } = this.shown();
    const strip = this.drawnStrip();
    const mark = this.drawnMark();
    const hidden = { symbol: 'none', silent: true, lineStyle: { opacity: 0 }, emphasis: { disabled: true } };
    return [
      ...(band
        ? [
            { type: 'line', name: 'Pás dolní', stack: 'band', data: [...band.lower], z: 1, ...hidden },
            {
              type: 'line',
              name: 'Pás',
              stack: 'band',
              data: bandHeights(band),
              z: 1,
              ...hidden,
              areaStyle: { color: token('--color-chart-band') },
            },
          ]
        : []),
      ...(mark && !this.columns()
        ? [
            {
              type: 'line',
              name: mark.label,
              data: [],
              markLine: {
                silent: true,
                symbol: 'none',
                lineStyle: { color: token('--color-border-dashed'), type: [3, 3], width: 1 },
                label: {
                  show: true,
                  position: 'end',
                  formatter: mark.label,
                  color: token('--color-text-secondary'),
                  fontFamily: token('--font-family'),
                  fontSize: 11,
                  padding: [3, 7],
                  borderRadius: 6,
                  borderWidth: 1,
                  borderColor: token('--color-border'),
                  backgroundColor: token('--color-surface-raised'),
                },
                data: [{ xAxis: this.drawnDays()[mark.index] }],
              },
            },
          ]
        : []),
      ...(points.length > 0
        ? [
            {
              type: 'scatter',
              name: 'Obchody',
              silent: true,
              z: 5,
              symbol: 'triangle',
              symbolSize: 10,
              data: points.map((point) => ({
                value: [point.index, point.value],
                symbolRotate: point.up ? 0 : 180,
                itemStyle: {
                  color: token(point.up ? '--color-kind-buy' : '--color-kind-sell'),
                  borderColor: token('--color-background'),
                  borderWidth: 1,
                },
              })),
            },
          ]
        : []),
      ...(strip
        ? [
            {
              type: 'line',
              name: strip.name,
              xAxisIndex: 1,
              yAxisIndex: 1,
              step: 'end',
              showSymbol: false,
              data: [...strip.values],
              lineStyle: { color: token('--color-chart-profit'), width: 1.2 },
              itemStyle: { color: token('--color-chart-profit') },
              areaStyle: { color: token('--color-chart-profit-area') },
            },
          ]
        : []),
    ];
  }

  /** The width of the widest label the value axis can show, with its gap. */
  private axisWidth(formatAxis: (value: number) => string, numeric: string): number {
    const values = this.shown()
      .series.flatMap((series) => series.values)
      .filter((value): value is number => value !== null);
    const max = Math.max(0, ...values);
    const min = Math.min(0, ...values);
    const context = this.host.ownerDocument.createElement('canvas').getContext('2d');
    if (!context) return 64;
    context.font = `12px ${numeric}`;
    const widths = [min, max, max * 1.25, min * 1.25].map((value) => context.measureText(formatAxis(value)).width);
    return Math.ceil(Math.max(...widths)) + 12;
  }
}
