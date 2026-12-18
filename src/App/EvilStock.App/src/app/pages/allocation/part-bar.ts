import { Component, computed, input } from '@angular/core';

/** A bar in the part's colour, as long as the part is against the largest one. */
@Component({
  selector: 'app-part-bar',
  template: `<span class="fill"></span>`,
  styles: `
    :host {
      display: block;
      height: 0.375rem;
      overflow: hidden;
      border-radius: 999px;
      background: var(--color-surface-muted);
    }

    .fill {
      display: block;
      width: calc(var(--fill) * 100%);
      height: 100%;
      border-radius: 999px;
      background: var(--tone-color);
    }
  `,
  host: { 'aria-hidden': 'true', '[style.--fill]': 'fill()' },
})
export class PartBar {
  /** The part over the largest part. */
  readonly value = input.required<number>();

  protected readonly fill = computed(() => String(Math.min(Math.max(this.value(), 0), 1)));
}
