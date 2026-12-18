import { Component, input } from '@angular/core';
import { type Params, RouterLink } from '@angular/router';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

/** A page the list links to. */
export interface LinkListItem {
  link: string;
  icon: IconName;
  label: string;
  description?: string;
}

/** A card of links to pages, each with an icon, a label and a description. */
@Component({
  selector: 'app-link-list',
  imports: [Icon, RouterLink],
  template: `
    <ul [attr.aria-label]="label()">
      @for (item of items(); track item.link) {
        <li>
          <a [routerLink]="item.link" [queryParams]="queryParams()">
            <span class="mark"><app-icon [name]="item.icon" /></span>
            <span class="texts">
              <span class="label">{{ item.label }}</span>
              @if (item.description; as description) {
                <span class="description">{{ description }}</span>
              }
            </span>
            <app-icon class="chevron" name="chevron-right" />
          </a>
        </li>
      }
    </ul>
  `,
  styleUrl: './link-list.css',
})
export class LinkList {
  readonly items = input.required<readonly LinkListItem[]>();
  readonly label = input.required<string>();
  /** The query every link carries. */
  readonly queryParams = input<Params | null>(null);
}
