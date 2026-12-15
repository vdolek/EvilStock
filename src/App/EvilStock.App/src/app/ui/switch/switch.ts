import { Component, input, model } from '@angular/core';

let nextId = 0;

/** A switch for one setting: the content is its label, an optional hint describes it, the track sits at the end. */
@Component({
  selector: 'app-switch',
  template: `<button
      type="button"
      role="switch"
      [attr.aria-checked]="checked()"
      [attr.aria-describedby]="hint() ? hintId : null"
      (click)="checked.set(!checked())"
    >
      <span class="label"><ng-content /></span>
      <span class="track" aria-hidden="true"><span class="thumb"></span></span>
    </button>
    @if (hint(); as hint) {
      <span class="hint" [id]="hintId">{{ hint }}</span>
    }`,
  styleUrl: './switch.css',
  host: { '[class.on]': 'checked()' },
})
export class Switch {
  readonly checked = model.required<boolean>();
  readonly hint = input<string>();

  protected readonly hintId = `switch-hint-${String(nextId++)}`;
}
