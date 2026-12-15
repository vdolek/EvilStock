import { Directive } from '@angular/core';

/** An amount, a coin quantity or a share count: blurred in the private mode. */
@Directive({
  selector: '[appPrivate]',
  host: { class: 'private-value' },
})
export class Private {}
