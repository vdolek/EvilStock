import { Directive } from '@angular/core';

/**
 * Styles a native `table`: column headers, rows divided by a line and numbers aligned right in cells with the
 * `end` class. On mobile a row wraps onto further lines and a cell with `data-label` shows the label before its
 * value. The styles are in `src/styles/data-list.css`.
 */
@Directive({
  selector: 'table[appDataList]',
  host: { class: 'data-list' },
})
export class DataList {}
