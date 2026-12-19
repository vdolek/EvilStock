import { Component, input } from '@angular/core';
import { Help } from '../help/help';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

let nextCardId = 0;

/**
 * A surface; with a heading it is a named region, with an optional icon and subtitle beside the heading, and
 * `[cardActions]` content sits right of the heading. On a phone the subtitle moves into a help beside the heading.
 */
@Component({
  selector: 'app-card',
  imports: [Help, Icon],
  template: `
    @if (heading(); as heading) {
      <header class="header">
        <div class="title">
          @if (icon(); as icon) {
            <span class="mark"><app-icon [name]="icon" /></span>
          }
          <div class="titles">
            <div class="heading-row">
              <h2 [id]="headingId">{{ heading }}</h2>
              @if (subtitle(); as subtitle) {
                <app-help class="subtitle-help" [heading]="heading" [text]="subtitle" />
              }
            </div>
            @if (subtitle(); as subtitle) {
              <p class="subtitle">{{ subtitle }}</p>
            }
          </div>
        </div>
        <div class="actions card-actions"><ng-content select="[cardActions]" /></div>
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
  readonly icon = input<IconName>();
  readonly subtitle = input<string>();
  /** The body without padding, for rows that reach the edges. */
  readonly flush = input(false);

  protected readonly headingId = `card-heading-${String(nextCardId++)}`;
}
