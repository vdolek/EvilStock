import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Params } from '@angular/router';
import { Help } from '../help/help';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

/** A page above this one. */
export interface Crumb {
  label: string;
  link: string;
  queryParams?: Params;
}

/**
 * The page's `h1` with an optional icon, subtitle, definition and the pages above it; projected content is the page's actions.
 * On mobile the top bar names a subpage, so its title is left to screen readers unless `titled`.
 */
@Component({
  selector: 'app-page-header',
  imports: [Help, Icon, RouterLink],
  template: `
    <div class="heading">
      @if (crumbs().length > 0) {
        <nav class="crumbs" aria-label="Drobečková navigace">
          @for (crumb of crumbs(); track crumb.label) {
            <a [routerLink]="crumb.link" [queryParams]="crumb.queryParams">{{ crumb.label }}</a>
            <app-icon name="chevron-right" />
          }
          <span aria-current="page">{{ heading() }}</span>
        </nav>
      }
      <div class="title">
        @if (icon(); as icon) {
          <span class="mark"><app-icon [name]="icon" /></span>
        }
        <div class="titles">
          <div class="name">
            <h1>{{ heading() }}</h1>
            @if (help(); as help) {
              <app-help [heading]="heading()" [text]="help" />
            }
          </div>
          @if (subtitle(); as subtitle) {
            <p>{{ subtitle }}</p>
          }
        </div>
      </div>
    </div>
    <div class="actions"><ng-content /></div>
  `,
  styleUrl: './page-header.css',
  host: { '[class.subpage]': 'isSubpage() && !titled()', '[class.titled]': 'titled()' },
})
export class PageHeader {
  readonly heading = input.required<string>();
  readonly subtitle = input<string>();
  readonly icon = input<IconName>();
  /** What the page shows, in a tooltip beside the title. */
  readonly help = input<string>();
  /** The way back from a detail to the pages it was opened from. */
  readonly crumbs = input<readonly Crumb[]>([]);
  /** A page under another one, named on mobile by the top bar. */
  readonly subpage = input(false);
  /** The title stays on mobile too, where the top bar names only the kind of page. */
  readonly titled = input(false);

  protected readonly isSubpage = computed(() => this.subpage() || this.crumbs().length > 0);
}
