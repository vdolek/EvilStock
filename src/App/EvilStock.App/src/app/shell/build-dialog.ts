import { Component, inject } from '@angular/core';
import { Button } from '../ui/button/button';
import { Dialog } from '../ui/dialog/dialog';
import { formatDateTime } from '../ui/format';
import { BuildDetails } from './build-details';

/** The version, the commit and the dates of the build the application runs. */
@Component({
  selector: 'app-build-dialog',
  imports: [Button, Dialog],
  template: `
    @if (details.build(); as build) {
      <app-dialog heading="O aplikaci" icon="info-circle" [(open)]="details.open">
        <dl>
          <dt>Verze</dt>
          <dd>{{ build.version }}</dd>
          <dt>Commit</dt>
          <dd>{{ build.commit?.slice(0, 7) ?? '–' }}</dd>
          <dt>Datum commitu</dt>
          <dd>{{ build.committedAt ? formatDateTime(build.committedAt) : '–' }}</dd>
          <dt>Sestaveno</dt>
          <dd>{{ build.builtAt ? formatDateTime(build.builtAt) : '–' }}</dd>
        </dl>
        <button dialogActions appButton type="button" icon="x" (click)="details.open.set(false)">Zavřít</button>
      </app-dialog>
    }
  `,
  styleUrl: './build-dialog.css',
})
export class BuildDialog {
  protected readonly details = inject(BuildDetails);
  protected readonly formatDateTime = formatDateTime;
}
