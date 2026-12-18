import { Component, computed, input, model } from '@angular/core';
import { arcs } from './arcs';

/** A slice of the donut, tinted by its tone class. */
export interface DonutSlice {
  readonly key: string;
  readonly value: number;
  readonly tone: string;
}

const outer = 100;
const inner = 70;
const edge = outer + 6;

/**
 * A ring of the slices with the projected content in its middle. Pointing at a slice makes it the active one, which
 * the page shares with its list; the slices are decoration beside the list, which carries the values.
 */
@Component({
  selector: 'app-donut',
  template: `
    <svg [attr.viewBox]="viewBox" aria-hidden="true">
      @for (slice of drawn(); track slice.key) {
        @if (slice.path) {
          <path
            [attr.d]="slice.path"
            [class]="slice.tone"
            [class.on]="active() === slice.key"
            [class.dim]="active() !== undefined && active() !== slice.key"
            (pointerenter)="active.set(slice.key)"
            (pointerleave)="active.set(undefined)"
          />
        }
      }
    </svg>
    <div class="middle"><ng-content /></div>
  `,
  styleUrl: './donut.css',
})
export class Donut {
  readonly slices = input.required<readonly DonutSlice[]>();
  readonly active = model<string | undefined>(undefined);

  protected readonly viewBox = [-edge, -edge, 2 * edge, 2 * edge].join(' ');
  protected readonly drawn = computed(() => {
    const slices = this.slices();
    const paths = arcs(
      slices.map((slice) => slice.value),
      outer,
      inner,
    );
    return slices.map((slice, index) => ({ ...slice, path: paths[index] }));
  });
}
