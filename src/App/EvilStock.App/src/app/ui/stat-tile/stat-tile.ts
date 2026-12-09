import { Component, input } from '@angular/core';

/** A label, a large number and an optional second line; `compact` is the smaller tile inside a card. */
@Component({
  selector: 'app-stat-tile',
  template: `
    <span class="label">{{ label() }}</span>
    <span class="value numeric">{{ value() }}</span>
    @if (detail(); as detail) {
      <span class="detail">{{ detail }}</span>
    }
  `,
  styleUrl: './stat-tile.css',
  host: { '[class.compact]': 'compact()' },
})
export class StatTile {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  readonly detail = input<string>();
  readonly compact = input(false);
}
