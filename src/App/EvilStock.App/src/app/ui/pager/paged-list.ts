import { Component, input, model } from '@angular/core';
import { BusyOverlay } from '../busy-overlay/busy-overlay';
import { Pager } from './pager';

/**
 * The rows of a list's page above its pager, in a flush card. While another page loads the shown rows stay dimmed
 * under a status; the pager stays usable.
 */
@Component({
  selector: 'app-paged-list',
  imports: [BusyOverlay, Pager],
  template: `
    <app-busy-overlay [busy]="loading()" text="Načítám stránku…" [flush]="true"><ng-content /></app-busy-overlay>
    <app-pager [total]="total()" [(page)]="page" [(pageSize)]="pageSize" />
  `,
  styleUrl: './paged-list.css',
})
export class PagedList {
  /** The items on all pages. */
  readonly total = input.required<number>();
  readonly loading = input.required<boolean>();
  /** 1-based. */
  readonly page = model.required<number>();
  readonly pageSize = model.required<number>();
}
