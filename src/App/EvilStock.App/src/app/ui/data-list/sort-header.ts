import {
  ApplicationRef,
  DestroyRef,
  Directive,
  ElementRef,
  EnvironmentInjector,
  computed,
  createComponent,
  effect,
  inject,
  input,
} from '@angular/core';
import { Icon } from '../icon/icon';
import { DataList } from './data-list';
import { SortDirection, toggleSort } from './sort';

/**
 * A button filling a column header of an `appDataList` table: sorts the table by its column, a second click
 * reverses. It ends with the direction's arrow and sets `aria-sort` on its header cell.
 */
@Directive({
  selector: 'button[appSortHeader]',
  host: {
    type: 'button',
    class: 'sort',
    '[class.active]': 'direction() !== undefined',
    '(click)': 'toggle()',
  },
})
export class SortHeader {
  private readonly list = inject(DataList);

  readonly column = input.required<string>({ alias: 'appSortHeader' });
  /** The direction of the first click. */
  readonly first = input<SortDirection>('descending');

  private readonly direction = computed(() => {
    const sort = this.list.sort();
    return sort?.column === this.column() ? sort.direction : undefined;
  });

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const iconElement = host.ownerDocument.createElement('app-icon');
    host.append(iconElement);
    const iconRef = createComponent(Icon, {
      environmentInjector: inject(EnvironmentInjector),
      hostElement: iconElement,
    });
    inject(ApplicationRef).attachView(iconRef.hostView);
    inject(DestroyRef).onDestroy(() => {
      iconRef.destroy();
    });

    effect(() => {
      const direction = this.direction();
      iconRef.setInput(
        'name',
        direction === undefined ? 'arrows-sort' : direction === 'ascending' ? 'arrow-up' : 'arrow-down',
      );
      host.parentElement?.setAttribute('aria-sort', direction ?? 'none');
    });
  }

  protected toggle(): void {
    this.list.sort.set(toggleSort(this.list.sort(), this.column(), this.first()));
  }
}
