import { Component, input, model } from '@angular/core';

/** A switch for one setting: the content is its label, an optional hint goes under it, the track sits at the end. */
@Component({
  selector: 'app-switch',
  template: `<button type="button" role="switch" [attr.aria-checked]="checked()" (click)="checked.set(!checked())">
    <span class="text">
      <span class="label"><ng-content /></span>
      @if (hint(); as hint) {
        <span class="hint">{{ hint }}</span>
      }
    </span>
    <span class="track" aria-hidden="true"><span class="thumb"></span></span>
  </button>`,
  styleUrl: './switch.css',
  host: { '[class.on]': 'checked()' },
})
export class Switch {
  readonly checked = model.required<boolean>();
  readonly hint = input<string>();
}
