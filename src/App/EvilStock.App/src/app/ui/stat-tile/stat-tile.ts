import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';
import { Help } from '../help/help';
import { Trend } from '../trend/trend';

/**
 * A label, a large number and an optional second line; `compact` is the smaller tile inside a card. With `trend`
 * the number is a gain or a loss; `detailValue` ends the second line, as a gain or a loss with `detailTrend`. With
 * `amount` both numbers blur in the private mode. `help` explains the label, `note` qualifies it. With `edge` the
 * top edge takes the tone's colour.
 */
@Component({
  selector: 'app-stat-tile',
  imports: [Help, Icon, Trend],
  template: `
    <span class="label">
      @if (icon(); as icon) {
        <app-icon [name]="icon" />
      }
      <span class="label-text"
        >{{ label() }}
        @if (note(); as note) {
          <span class="note">{{ note }}</span>
        }
      </span>
      @if (help(); as help) {
        <app-help [heading]="label()" [text]="help" />
      }
    </span>
    @let trendValue = trend();
    @if (trendValue !== undefined) {
      <app-trend class="value" [class.private-value]="amount()" [value]="trendValue" [text]="value()" />
    } @else {
      <span class="value numeric" [class.private-value]="amount()">{{ value() }}</span>
    }
    @if (detail(); as detail) {
      <span class="detail">
        @if (detailIcon(); as icon) {
          <app-icon [name]="icon" />
        }
        {{ detail }}
        @if (detailValue(); as detailValue) {
          @let detailTrendValue = detailTrend();
          @if (detailTrendValue !== undefined) {
            <app-trend [class.private-value]="amount()" [value]="detailTrendValue" [text]="detailValue" />
          } @else {
            <span class="numeric" [class.private-value]="amount()">{{ detailValue }}</span>
          }
        }
      </span>
    }
    <ng-content />
  `,
  styleUrl: './stat-tile.css',
  host: { '[class.compact]': 'compact()', '[class.edged]': 'edge()' },
})
export class StatTile {
  readonly label = input.required<string>();
  readonly icon = input<IconName>();
  /** A short definition of the label, in a tooltip. */
  readonly help = input<string>();
  readonly note = input<string>();
  readonly amount = input(false);
  readonly value = input.required<string>();
  /** The number the value shows, for its direction; leave out for a value that is no gain or loss. */
  readonly trend = input<number>();
  readonly detail = input<string>();
  readonly detailIcon = input<IconName>();
  readonly detailValue = input<string>();
  readonly detailTrend = input<number>();
  readonly compact = input(false);
  readonly edge = input(false);
}
