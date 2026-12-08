import { Component, input } from '@angular/core';

/** The page's `h1` with an optional subtitle; projected content is the page's actions. */
@Component({
  selector: 'app-page-header',
  template: `
    <div class="titles">
      <h1>{{ heading() }}</h1>
      @if (subtitle(); as subtitle) {
        <p>{{ subtitle }}</p>
      }
    </div>
    <div class="actions"><ng-content /></div>
  `,
  styleUrl: './page-header.css',
})
export class PageHeader {
  readonly heading = input.required<string>();
  readonly subtitle = input<string>();
}
