import { Component, computed, input } from '@angular/core';
import { formatShare } from '../format';

/** A part of a whole: a bar filled by the part and its percentage. */
@Component({
  selector: 'app-share',
  template: `<span class="bar" aria-hidden="true"><span class="fill"></span></span
    ><span class="text">{{ text() }}</span>`,
  styleUrl: './share.css',
  host: { '[style.--share]': 'fill()' },
})
export class Share {
  /** The part as a fraction of the whole. */
  readonly value = input.required<number>();

  protected readonly text = computed(() => formatShare(this.value()));
  protected readonly fill = computed(() => String(Math.min(Math.max(this.value(), 0), 1)));
}
