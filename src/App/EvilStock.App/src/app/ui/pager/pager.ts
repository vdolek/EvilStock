import { Component, computed, input, model } from '@angular/core';
import { Button } from '../button/button';
import { formatCount } from '../format';
import { Select } from '../select/select';

/** Moves through the pages of a list: the shown range, the page size and the previous and next page. */
@Component({
  selector: 'app-pager',
  imports: [Button, Select],
  templateUrl: './pager.html',
  styleUrl: './pager.css',
  host: { role: 'navigation', 'aria-label': 'Stránkování' },
})
export class Pager {
  /** The items on all pages. */
  readonly total = input.required<number>();
  /** 1-based. */
  readonly page = model.required<number>();
  readonly pageSize = model.required<number>();
  readonly sizes = input<readonly number[]>([20, 50, 100]);

  protected readonly pages = computed(() => Math.max(1, Math.ceil(this.total() / this.pageSize())));
  protected readonly range = computed(() => {
    const total = this.total();
    if (total === 0) return '0 z 0';
    const page = Math.min(this.page(), this.pages());
    const first = (page - 1) * this.pageSize() + 1;
    const last = Math.min(page * this.pageSize(), total);
    return `${formatCount(first)}–${formatCount(last)} z ${formatCount(total)}`;
  });

  protected chooseSize(event: Event): void {
    if (!(event.target instanceof HTMLSelectElement)) return;
    this.pageSize.set(Number(event.target.value));
    this.page.set(1);
  }
}
