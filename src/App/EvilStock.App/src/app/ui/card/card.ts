import { Component, input } from '@angular/core';

let nextCardId = 0;

/** A surface; with a heading it is a named region, and `[cardActions]` content sits right of the heading. */
@Component({
  selector: 'app-card',
  template: `
    @if (heading(); as heading) {
      <header class="header">
        <h2 [id]="headingId">{{ heading }}</h2>
        <div class="actions"><ng-content select="[cardActions]" /></div>
      </header>
    }
    <div class="body" [class.flush]="flush()"><ng-content /></div>
  `,
  styleUrl: './card.css',
  host: {
    '[attr.role]': "heading() ? 'region' : null",
    '[attr.aria-labelledby]': 'heading() ? headingId : null',
  },
})
export class Card {
  readonly heading = input<string>();
  /** The body without padding, for rows that reach the edges. */
  readonly flush = input(false);

  protected readonly headingId = `card-heading-${String(nextCardId++)}`;
}
