import { Component, input } from '@angular/core';

/** The mark of a legend item: a line of the chart, a column or a marker. */
export type LegendMark = 'line' | 'bold' | 'pale' | 'dashed' | 'dotted' | 'square' | 'dot' | 'hatched' | 'buy' | 'sell';

/** The legend of a chart: its items wrap from the left. The colour of an item is its `--tone-color`. */
@Component({
  selector: 'app-chart-legend',
  template: '<ng-content />',
  styleUrl: './chart-legend.css',
  host: { role: 'list' },
})
export class ChartLegend {}

/** An item of a chart legend: its mark in the colour of its tone class, then its projected label. */
@Component({
  selector: 'app-legend-item',
  template: '<span class="mark" [class]="mark()"></span><ng-content />',
  styleUrl: './legend-item.css',
  host: { role: 'listitem' },
})
export class LegendItem {
  readonly mark = input.required<LegendMark>();
}
