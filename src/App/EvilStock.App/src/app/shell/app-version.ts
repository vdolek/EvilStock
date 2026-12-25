import { Component, inject } from '@angular/core';
import { Button } from '../ui/button/button';
import { BuildDetails } from './build-details';

/** The version of the application; a press opens the layout's dialog about the build. */
@Component({
  selector: 'app-version',
  imports: [Button],
  template: `
    @if (details.build(); as build) {
      <button
        appButton
        class="version"
        type="button"
        variant="ghost"
        icon="info-circle"
        aria-haspopup="dialog"
        [small]="true"
        (click)="details.open.set(true)"
      >
        Verze {{ build.version }}
      </button>
    }
  `,
  styleUrl: './app-version.css',
})
export class AppVersion {
  protected readonly details = inject(BuildDetails);
}
