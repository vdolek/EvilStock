import { Directive, model } from '@angular/core';
import { Sort } from './sort';

/**
 * Styles a native `table`: column headers, rows divided by a line and numbers aligned right in cells with the
 * `end` class. On mobile a row wraps onto further lines and a cell with `data-label` shows the label before its
 * value. A `th[appSortHeader]` sorts by its column through `sort`. The styles are in `src/styles/data-list.css`.
 */
@Directive({
  selector: 'table[appDataList]',
  host: { class: 'data-list' },
})
export class DataList {
  readonly sort = model<Sort>();
}
