import { Component, computed, input, model } from '@angular/core';
import { Button } from '../button/button';
import { Select } from '../select/select';
import { Sort, SortDirection } from './sort';

export interface SortOption {
  readonly column: string;
  readonly label: string;
  readonly first: SortDirection;
}

/** Chooses the sort column and direction of a data list on mobile, where its column headers are hidden. */
@Component({
  selector: 'app-sort-select',
  imports: [Button, Select],
  template: `
    <app-select icon="arrows-sort">
      <select aria-label="Řadit podle" [value]="sort().column" (change)="choose($event)">
        @for (option of options(); track option.column) {
          <option [value]="option.column" [selected]="option.column === sort().column">{{ option.label }}</option>
        }
      </select>
    </app-select>
    <button
      appButton
      type="button"
      [icon]="ascending() ? 'arrow-up' : 'arrow-down'"
      [iconOnly]="true"
      [attr.aria-label]="ascending() ? 'Řadit sestupně' : 'Řadit vzestupně'"
      (click)="reverse()"
    ></button>
  `,
  styleUrl: './sort-select.css',
})
export class SortSelect {
  readonly options = input.required<readonly SortOption[]>();
  readonly sort = model.required<Sort>();

  protected readonly ascending = computed(() => this.sort().direction === 'ascending');

  protected choose(event: Event): void {
    const column = (event.target as HTMLSelectElement).value;
    const option = this.options().find((candidate) => candidate.column === column);
    if (option) this.sort.set({ column, direction: option.first });
  }

  protected reverse(): void {
    this.sort.update((sort) => ({ ...sort, direction: sort.direction === 'ascending' ? 'descending' : 'ascending' }));
  }
}
